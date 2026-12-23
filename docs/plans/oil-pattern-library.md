# Oil Pattern Library (#325)

Staff list, filter, add, edit and delete oil patterns on a new Management Portal page under **Seasons > Oil Patterns**, and
see which tournaments use each one.

## Implementing this plan

This file is about 3,700 lines. **Do not read it all.** Read, in this order:

1. This section.
2. "Decisions locked in during scoping", with its UI flow.
3. "Phase 1 notes" and "Phase 2 notes".
4. "Commit plan".
5. Only the sections the current commit needs (map below).

**When two parts disagree:** decisions, then this section and the phase notes, then the code drafts, then #325 and the
docs. Where the repo's names differ from the plan's, the repo wins: fix the plan when you find one.

**State of the drafts.** Planning only: nothing has been compiled or tested. The mockups were opened in a browser; no
Blazor was. The riskiest existing names were checked against the repo on 2026-12-22. The drafts show each file's final
form, so two cannot be copied whole:

- `OilPattern.cs` includes `Version`, which belongs to commit 4. Leave it and the factory's `version` out of commit 3,
  or EF will expect a column.
- The "Contracts" and "TestFactory signatures" sections cover several commits. Add only what the current commit uses.

**For each commit:**

1. Read its entry and its sections.
2. Make the changes in this session.
3. Run `dotnet build`, then the tests below. Show failures, not whole logs.
4. Fix failures. Update the plan if the code moved away from it.
5. Stage the files by name, commit with the entry's subject and the session's attribution lines, and tick the box.

| Commits | Tests (integration tests need Docker) |
| --- | --- |
| 1 | None |
| 2 | `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Security"`, then `dotnet test --project tests/Neba.Website.Tests` |
| 3, 4, 5, 7, 8, 9 | `dotnet test --project tests/Neba.Api.Tests` (holds the architecture tests); for 3 also build the website |
| 6 | Both test projects, then `npm run test:e2e -- tests/e2e/TournamentPortal.spec.ts` |
| 10 | `dotnet test --project tests/Neba.Website.Tests`, then `npm run test:e2e -- tests/e2e/TournamentPortal.spec.ts` |
| 11 | `dotnet test --project tests/Neba.Website.Tests` and the Jest script in `package.json` |
| 12, 13, 14 | `dotnet test --project tests/Neba.Website.Tests`, then `npm run test:e2e -- tests/e2e/OilPatterns.spec.ts` |
| 15 | Both test projects in full, then `npm run test:e2e` |

**Do not:**

- Spawn subagents.
- Add a paged or filtered list endpoint, or change `GET /oil-patterns`.
- Add a "used by" column to the list, or a rate limit, or a feature flag.
- Call the real Kegel site from a test.
- Run `data-migration/Website Port.linq`; it wipes patterns.
- Build the season planner (#324) or add a Home line.
- Push or open a PR unless asked.

**Before and during specific commits**

| Commit | Check |
| --- | --- |
| 2 | Search both test projects for tests that assume Managers lack `Tournaments.SetLanePattern`. |
| 3 | Check FluentValidation's behaviour on a null `OilPattern` with `SetValidator`. |
| 4 | Read the generated migration: it replaces one foreign key and adds no real column. |
| 5 | Confirm the retry option names and the exception types against current docs (Context7). |
| 7 | Confirm EF translates the nested tournament projection. |
| 11 | Try the two stacked range inputs in Safari first. If they fail there, stop and ask. |
| 12 | Check that fast filter changes cannot overwrite what is being typed in the search box. |
| 13, 14 | Check that the warning holder survives the move from the add page to the pattern page. |
| 15 | Screenshots need the stack running. |

**Commit to section map.** "P1" is under "Phase 1: API", "P2" under "Phase 2: UI".

| Commit | Sections |
| --- | --- |
| 1 | None |
| 2 | P1 "Security" |
| 3 | P1 "Domain", "Shared by create and update", `C/OilPatternInput.cs` in "Contracts" |
| 4 | P1 "Database layer", "Set pattern", `Version` in "Domain" |
| 5 | P1 "Kegel check", "Kegel" |
| 6 | P1 "Create", `KegelCheckResultMapping.cs` in "Shared by create and update", "Contracts" |
| 7 | P1 "Get one record", the `GetOilPatternRecord` files in "Database layer", "Contracts" |
| 8 | P1 "Update", "Contracts" |
| 9 | P1 "Delete", "Contracts" |
| 10 | P2 "Shared pieces" (all but the warning holder), "Lane Pattern page" |
| 11 | P2 "Components" (`SortableHeader`, `RangeSlider`) |
| 12 | P2 "Module and registration", "Pages" (list and list query), `LaneStrip` in "Components", "Mockups" |
| 13 | P2 "Pages" (pattern page), `OilPatternWarningHandoff` in "Shared pieces", `Program.cs` in "Module and registration", "Mock API", "Mockups" |
| 14 | P2 "Pages" (add page), "Mockups" |
| 15 | P2 "Docs" |

Tests for any commit: P1 "Tests" and "Database integration tests", P2 "Tests".

**Progress**

- [x] 1. Plan the Oil Pattern Library
- [x] 2. Add the oil pattern permissions and let Managers set lane patterns
- [x] 3. Limit oil pattern values and let a pattern be changed
- [x] 4. Stop a delete from removing a tournament's pattern
- [x] 5. Check Kegel IDs against Kegel's library
- [x] 6. Check the Kegel ID when a pattern is added
- [x] 7. Add an endpoint to read one oil pattern
- [x] 8. Add an endpoint to edit an oil pattern
- [x] 9. Add an endpoint to delete an unused oil pattern
- [x] 10. Share the oil pattern form with the Lane Pattern page
- [x] 11. Add a two-handle slider and a sortable table header
- [x] 12. Add the Oil Patterns list under Seasons
- [x] 13. Add the oil pattern page
- [x] 14. Add the page for adding an oil pattern
- [x] 15. Document the Oil Pattern Library

## Decisions locked in during scoping

All dated 2026-12-22.

- **Not critical.** No money or personal data, so no separate NFR targets.
- **#325 is built before #324.** It creates the `Seasons` sidebar group, the `Oil Patterns` module and its permissions.
  #324 adds the season planner page to the same module. *Supersedes* #324's "new `Seasons` group" and #325's "follows
  #324". Both tickets are updated.
- **Permissions.** `OilPatterns.View`, `OilPatterns.Create`, `OilPatterns.Edit` and `OilPatterns.Delete`, each held by
  Admin, Webmaster, Manager and Tournament Director.
- **Adding a pattern** (`POST /oil-patterns`) checks `OilPatterns.Create`. *Supersedes* #307's plan, which guards it
  with `Tournaments.SetLanePattern`.
- **Managers get `Tournaments.SetLanePattern`,** so everyone who can open the library may see an unrevealed pattern and
  the "where used" list hides nothing. They can also set and remove a tournament's pattern. *Supersedes* #307.
- **Patterns are added in two places:** the library, and the quick add on the Tournament Portal's Lane Pattern page,
  with the same form and endpoint. An exception to "the same action never lives in two places" in
  `docs/architecture/management-portal.md`.
- **Filters** are two-handle sliders, held in the address with the name search and page number:

  | Slider | Range | Step |
  | --- | --- | --- |
  | Distance | 28 to 58 ft | 1 |
  | Ratio (higher of left and right) | 0:1 to 10:1 | 0.5 |
  | Volume | 0 to 50 mL | 0.5 |

  A handle at either end means **no limit** (a ratio of 14:1 shows when the top handle is at 10).
- **Kegel ID is optional.** When one is given, the API GETs `https://patternlibrary.kegel.net/pattern/{id}` with
  redirects off.
  - The site sometimes answers 404 for a good ID and succeeds on the next try, so the API **retries before rejecting**.
  - An ID that still fails (404, or a redirect to `/404`) is rejected with a validation error.
  - A site that is down or times out: save, and warn that the ID was not checked.
  - A name that differs from the page title (ignoring case and extra spaces): save, and warn with Kegel's name.
- **List columns.** No usage count. The `Kegel` column holds a **View** link, blank with no Kegel ID.
- **Sorting.** Name, distance, volume, ratio (higher side) and category headers sort, first click ascending, next
  descending. Kegel does not.
- **Filtering, sorting and paging happen in the website** (product owner, 2026-12-22). The library will hold a few
  hundred patterns, at most about a thousand, so the page loads them all once from the existing public
  `GET /oil-patterns`. No new list endpoint. *Supersedes* the earlier paged `ListOilPatternRecords` design and, for this
  list, "paged from day one" at the API; the screen still shows pages of 25.
- **Wording.** On screen the pattern's length is **Distance**; code, API and glossary keep `Length`.
- **Used by** links go to the public tournament page, `/tournaments/{id}`.
- **Edit** is always allowed, including for a pattern in use.
- **Delete** is refused while any tournament uses the pattern, with the tournaments named. The API and the foreign key
  both enforce it. A pattern that is later swapped off or removed from its tournaments can be deleted again.
- **Length and ratio categories** are computed from the numbers. Nothing new is stored for them.
- **Defaults taken (correct any):**
  - The Kegel check runs on add, and on edit only when the Kegel ID or the name changes.
  - A page whose title is not in Kegel's form (a maintenance page, say) saves with "not checked".
  - Longest pattern 60 ft; volume below 100 mL; ratios below 100.
  - The Kegel check is off in Development, so local saves warn "not checked". No test calls the real site.
  - Create returns 201 with `Location`; update returns 200 with warnings.
  - Delete sends no version: any unused pattern can be deleted.
  - The Kegel ID box also takes a pasted Kegel address.
  - Kegel warnings from the add page show once on the new pattern's page.
  - A save over someone else's change keeps what was typed and offers **Reload**.
  - A filter, sort or page change replaces the history entry.
  - One help page covers all three screens.
- **`Seasons` sits above Tax Reporting** in the sidebar.
- **Mockups approved:** `list-2.html` for the list, `add.html` and `pattern.html`.

### UI flow

1. **Library list** (`/management/oil-patterns`): all patterns loaded once, shown 25 a page, sorted by name. Columns: name, distance, volume,
   left and right ratio, category, Kegel link (**View**, blank when there is none). Name search and the three sliders. Click a
   header to sort.
   **Add pattern** in the page header. A row opens the pattern.
2. **Add pattern** (`/management/oil-patterns/new`): name, Kegel ID, distance, volume, left ratio, right ratio. Kegel
   warnings show on the next screen.
3. **Pattern page** (`/management/oil-patterns/{id}`): the same fields, editable, with the computed categories. Beside
   them, the tournaments using it (name, season, date), each a link. **Delete** asks to confirm, and is disabled with
   the reason beside it while the pattern is in use. A save over someone else's change is refused.
4. **Lane Pattern page** (Tournament Portal, existing): **Add new** stays, with the same form, checks and warnings.

## Phase 1: API

*(Code draft confirmed 2026-12-22. Nothing compiled.)* Paths: `API` = `src/Neba.Api`, `T` = `API/Features/Tournaments`,
`C` = `src/Neba.Api.Contracts/OilPatterns`. Order within the phase follows the commit plan.

### Kegel check (`API/Kegel/`, beside `AzureMaps` and `Discord`)

- `IKegelPatternLibrary`, `KegelPatternLibrary` (typed client, redirects off, reads the page title),
  `KegelConfiguration`, `KegelSettings` (`BaseAddress`, `Enabled`). Register in `API/InfrastructureConfiguration.cs`.
- Retry: 2 retries, 500 ms apart, on 404 and a redirect to `/404` as well as the usual failures; 2.5 s an attempt, 7 s in all,
  inside the website's 10 s. An unknown ID answers `302` to `/404` (checked 2026-12-22).

| Result after retries | Save |
| --- | --- |
| 404 or a redirect to `/404`, or the bare title `Kegel Pattern Library` | Refused (422) |
| Timeout, network error, 5xx, 429, any other status, or a title of another form | Saved, warning `kegelNotChecked` |
| Name differs from Kegel's | Saved, warning `kegelNameMismatch` with Kegel's name |

- `Enabled` is false in Development, so local saves warn "not checked". No test calls the real site.

### Handlers and endpoints

Each new use case is a folder under `T/` with endpoint, summary, command or query, handler and DTO.

| Use case | Route | Permission | Notes |
| --- | --- | --- | --- |
| `GetOilPatternRecord` | `GET /oil-patterns/{oilPatternId}` | View | With `Version` and the tournaments using it, newest first. `NoStorePreProcessor`. 404. |
| `UpdateOilPattern` | `PUT /oil-patterns/{oilPatternId}` | Edit | Compares `Version`; Kegel check only if the ID or name changed. 200 with warnings; 409, 422. |
| `DeleteOilPattern` | `DELETE /oil-patterns/{oilPatternId}` | Delete | Missing is 204. In use is 409 naming the tournaments, also when the foreign key refuses it. |

### Database layer

Paths are under `src/Neba.Api/`.

#### `Database/Configurations/OilPatternConfiguration.cs`

Add after `HasAlternateKey`:

```csharp
// Optimistic concurrency token: PostgreSQL's xmin. Assigning the pattern to a tournament does not change it.
builder.Property(pattern => pattern.Version)
    .HasColumnName("xmin")
    .HasColumnType("xid")
    .IsRowVersion();
```

Change the relationship's delete behavior:

```csharp
// A pattern a tournament uses cannot be deleted. NoAction, not Restrict: PostgreSQL 18 reports a Restrict
// violation with another error code, which would not surface as ReferenceConstraintException.
builder.HasMany(oilPattern => oilPattern.Tournaments)
    .WithOne(tournamentOilPattern => tournamentOilPattern.OilPattern)
    .HasPrincipalKey(pattern => pattern.Id)
    .HasForeignKey(tournamentOilPattern => tournamentOilPattern.OilPatternId)
    .OnDelete(DeleteBehavior.NoAction);
```

`TournamentOilPatternConfigurationTests` builds its own model with `Cascade` on the pattern side; change it to match.

#### Migration `AddOilPatternVersionAndRestrictDelete`

`dotnet ef migrations add AddOilPatternVersionAndRestrictDelete --context AppDbContext --output-dir Database/Migrations`
(see the `add-ef-migration` skill). Expected: `Up` drops
`fk_tournament_oil_patterns_oil_patterns_oil_pattern_id` and adds it again with `ReferentialAction.NoAction`
(principal `app.oil_patterns.domain_id`); `Down` puts `Cascade` back. EF also emits `AddColumn xmin` (`xid`), for which
Npgsql writes no SQL. No data changes.

#### `Features/Tournaments/GetOilPatternRecord/` query and DTOs

One file each.

```csharp
/// <summary>Asks for one oil pattern and the tournaments using it, for staff. Not cached.</summary>
internal sealed record GetOilPatternRecordQuery
    : IQuery<ErrorOr<OilPatternRecordDto>>
{
    public required OilPatternId OilPatternId { get; init; }
}

internal sealed record OilPatternRecordDto
{
    public required OilPatternId Id { get; init; }
    public required string Name { get; init; }
    public required int Length { get; init; }
    public required decimal Volume { get; init; }
    public required decimal LeftRatio { get; init; }
    public required decimal RightRatio { get; init; }
    public Guid? KegelId { get; init; }
    public required string LengthCategory { get; init; }
    public required string RatioCategory { get; init; }
    public required uint Version { get; init; }
    public required IReadOnlyCollection<OilPatternTournamentDto> Tournaments { get; init; }
}

internal sealed record OilPatternTournamentDto
{
    public required TournamentId Id { get; init; }
    public required string Name { get; init; }
    public required string Season { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
}
```

#### `Features/Tournaments/GetOilPatternRecord/GetOilPatternRecordQueryHandler.cs`

```csharp
using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<GetOilPatternRecordQuery, ErrorOr<OilPatternRecordDto>>
{
    public async Task<ErrorOr<OilPatternRecordDto>> HandleAsync(
        GetOilPatternRecordQuery query, CancellationToken cancellationToken)
    {
        var row = await appDbContext.OilPatterns
            .AsNoTracking()
            .Where(pattern => pattern.Id == query.OilPatternId)
            .Select(pattern => new
            {
                pattern.Id,
                pattern.Name,
                pattern.Length,
                pattern.Volume,
                pattern.LeftRatio,
                pattern.RightRatio,
                pattern.KegelId,
                pattern.Version,
                Tournaments = pattern.Tournaments
                    .OrderByDescending(link => link.Tournament.StartDate)
                    .ThenBy(link => link.Tournament.Id)
                    .Select(link => new OilPatternTournamentDto
                    {
                        Id = link.Tournament.Id,
                        Name = link.Tournament.Name,
                        Season = link.Tournament.Season.Description,
                        StartDate = link.Tournament.StartDate,
                        EndDate = link.Tournament.EndDate
                    })
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (row is null)
        {
            return OilPatternErrors.NotFound(query.OilPatternId);
        }

        return new OilPatternRecordDto
        {
            Id = row.Id,
            Name = row.Name,
            Length = row.Length,
            Volume = row.Volume,
            LeftRatio = row.LeftRatio,
            RightRatio = row.RightRatio,
            KegelId = row.KegelId,
            LengthCategory = PatternLengthCategory.FromLength(row.Length).Name,
            RatioCategory = PatternRatioCategory.FromRatios(row.LeftRatio, row.RightRatio).Name,
            Version = row.Version,
            Tournaments = row.Tournaments
        };
    }
}
```

#### Database integration tests

All `[IntegrationTest]`, `[Component("Tournaments")]`, on `AppDbContextFixture`.

| Class | DisplayName |
| --- | --- |
| `Database/Configurations/OilPatternConfigurationTests` | Deleting a pattern a tournament uses should be refused by the foreign key |
| | A pattern removed from its tournament should be deletable |
| | Deleting a tournament should remove its link and keep the pattern |
| | A second save from an old read should be refused |
| | Saving another pattern's Kegel ID on update should violate the unique index |
| `GetOilPatternRecordQueryHandlerTests` | The pattern should come with its tournaments and season names, newest first |
| | An unused pattern should come with no tournaments and its current version |
| | A missing pattern should return not found |

### API layer

#### Domain

##### `T/Domain/OilPattern.cs` (edits; keep the XML comments, add `using System.Globalization;` only if the analyzers ask)
```csharp
public const int MaxLength = 60;
public const decimal VolumeLimit = 100m;   // exclusive
public const decimal RatioLimit = 100m;    // exclusive

public required OilPatternId Id { get; init; }
public string Name { get; internal set; } = string.Empty;
public int Length { get; internal set; }
public decimal Volume { get; internal set; }
public decimal LeftRatio { get; internal set; }
public decimal RightRatio { get; internal set; }
public Guid? KegelId { get; internal set; }

/// <summary>Row version; a save over someone else's change is refused.</summary>
public uint Version { get; internal set; }

public static ErrorOr<OilPattern> Create(
    string name, int length, decimal volume, decimal leftRatio, decimal rightRatio, Guid? kegelId = null)
{
    var valid = Validate(name, length, volume, leftRatio, rightRatio);

    if (valid.IsError)
    {
        return valid.Errors;
    }

    return new OilPattern
    {
        Id = OilPatternId.New(),
        Name = name,
        Length = length,
        Volume = volume,
        LeftRatio = leftRatio,
        RightRatio = rightRatio,
        KegelId = kegelId
    };
}

/// <summary>Replaces the pattern's details, under the same rules as <see cref="Create"/>.</summary>
public ErrorOr<Updated> Update(
    string name, int length, decimal volume, decimal leftRatio, decimal rightRatio, Guid? kegelId)
{
    var valid = Validate(name, length, volume, leftRatio, rightRatio);

    if (valid.IsError)
    {
        return valid.Errors;
    }

    Name = name;
    Length = length;
    Volume = volume;
    LeftRatio = leftRatio;
    RightRatio = rightRatio;
    KegelId = kegelId;

    return Result.Updated;
}

/// <summary>A pattern that any tournament uses cannot be deleted.</summary>
public ErrorOr<Success> EnsureCanDelete(IReadOnlyCollection<string> tournamentNames)
{
    ArgumentNullException.ThrowIfNull(tournamentNames);

    return tournamentNames.Count == 0
        ? Result.Success
        : OilPatternErrors.InUse(tournamentNames);
}

private static ErrorOr<Success> Validate(
    string name, int length, decimal volume, decimal leftRatio, decimal rightRatio)
{
    if (string.IsNullOrWhiteSpace(name))
    {
        return OilPatternErrors.NameRequired;
    }

    if (length <= 0)
    {
        return OilPatternErrors.LengthMustBePositive;
    }

    if (length > MaxLength)
    {
        return OilPatternErrors.LengthTooLong;
    }

    if (volume <= 0)
    {
        return OilPatternErrors.VolumeMustBePositive;
    }

    if (volume >= VolumeLimit)
    {
        return OilPatternErrors.VolumeTooLarge;
    }

    if (leftRatio < 0)
    {
        return OilPatternErrors.LeftRatioInvalid;
    }

    if (leftRatio >= RatioLimit)
    {
        return OilPatternErrors.LeftRatioTooLarge;
    }

    if (rightRatio < 0)
    {
        return OilPatternErrors.RightRatioInvalid;
    }

    if (rightRatio >= RatioLimit)
    {
        return OilPatternErrors.RightRatioTooLarge;
    }

    return Result.Success;
}
```

##### `T/Domain/OilPatternErrors.cs` (add)
```csharp
public static Error LengthTooLong
    => Error.Validation("OilPattern.Length.TooLong", "Length must be 60 feet or less.");

public static Error VolumeTooLarge
    => Error.Validation("OilPattern.Volume.TooLarge", "Volume must be below 100 mL.");

public static Error LeftRatioTooLarge
    => Error.Validation("OilPattern.LeftRatio.TooLarge", "Left ratio must be below 100.");

public static Error RightRatioTooLarge
    => Error.Validation("OilPattern.RightRatio.TooLarge", "Right ratio must be below 100.");

public static Error KegelIdNotFound
    => Error.Validation("OilPattern.KegelId.NotFound", "Kegel has no pattern with this ID.");

public static Error KegelIdNotAPattern
    => Error.Validation("OilPattern.KegelId.NotAPattern", "This Kegel ID does not open a pattern.");

public static Error NotFound(OilPatternId id)
    => Error.NotFound("OilPattern.NotFound", "The oil pattern was not found.",
        new Dictionary<string, object> { { "OilPatternId", id.Value.ToString() } });

public static Error ConcurrentChange
    => Error.Conflict("OilPattern.ConcurrentChange",
        "Someone else changed this pattern. Reload it and try again.");

public static Error InUse(IReadOnlyCollection<string> tournamentNames)
    => Error.Conflict("OilPattern.InUse",
        $"This pattern cannot be deleted. It is used by: {string.Join("; ", tournamentNames)}.",
        new Dictionary<string, object> { { "Tournaments", tournamentNames } });
```

#### Kegel

##### `API/Kegel/IKegelPatternLibrary.cs`
```csharp
namespace Neba.Api.Kegel;

/// <summary>Checks a pattern ID against Kegel's public library.</summary>
internal interface IKegelPatternLibrary
{
    Task<KegelCheckResult> CheckAsync(Guid kegelId, string name, CancellationToken cancellationToken);
}
```

##### `API/Kegel/KegelCheckResult.cs`
```csharp
namespace Neba.Api.Kegel;

internal enum KegelCheckOutcome
{
    Matched,
    NameMismatch,
    NotChecked,
    NotFound,
    NotAPattern
}

internal sealed record KegelCheckResult(KegelCheckOutcome Outcome, string? KegelName = null);
```

##### `API/Kegel/KegelWarning.cs`
```csharp
namespace Neba.Api.Kegel;

/// <summary>Something staff should know about a saved Kegel ID.</summary>
public sealed record KegelWarning(string Code, string? KegelName = null);
```

##### `API/Kegel/KegelSettings.cs`
```csharp
namespace Neba.Api.Kegel;

internal sealed class KegelSettings
{
    public const string SectionName = "Kegel";

    public Uri BaseAddress { get; init; } = null!;

    public bool Enabled { get; init; } = true;
}
```
If `null!` is unwelcome, default it to `new("https://patternlibrary.kegel.net/")` and suppress S1075.

##### `API/Kegel/KegelPatternLibrary.cs`
```csharp
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Options;

using Polly;

namespace Neba.Api.Kegel;

internal sealed partial class KegelPatternLibrary(
    HttpClient httpClient,
    IOptions<KegelSettings> settings,
    ILogger<KegelPatternLibrary> logger)
    : IKegelPatternLibrary
{
    private const string LibraryName = "Kegel Pattern Library";
    private const string TitleSuffix = "| " + LibraryName;
    private const int MaxCharacters = 512 * 1024;

    // Covers the body too: with ResponseHeadersRead, the pipeline's timeouts end at the headers.
    private static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(7);

    public async Task<KegelCheckResult> CheckAsync(Guid kegelId, string name, CancellationToken cancellationToken)
    {
        if (!settings.Value.Enabled)
        {
            return new(KegelCheckOutcome.NotChecked);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeLimit);

        try
        {
            using var response = await httpClient.GetAsync(
                new Uri($"pattern/{kegelId:D}", UriKind.Relative),
                HttpCompletionOption.ResponseHeadersRead,
                timeout.Token);

            if (IsMissing(response))
            {
                return new(KegelCheckOutcome.NotFound);
            }

            if (response.StatusCode != HttpStatusCode.OK)
            {
                logger.LogKegelUnexpectedStatus(kegelId, (int)response.StatusCode);
                return new(KegelCheckOutcome.NotChecked);
            }

            var title = await ReadTitleAsync(response.Content, timeout.Token);

            return Compare(title, name);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or IOException or ExecutionRejectedException
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogKegelCheckFailed(exception, kegelId);
            return new(KegelCheckOutcome.NotChecked);
        }
    }

    // Kegel answers an unknown ID with a redirect to /404. Any other redirect says nothing about the ID.
    internal static bool IsMissing(HttpResponseMessage response)
        => response.StatusCode == HttpStatusCode.NotFound
            || ((int)response.StatusCode is >= 300 and < 400
                && response.Headers.Location is { } location
                && new Uri(AnyHost, location).AbsolutePath == "/404");

    private static KegelCheckResult Compare(string? title, string name)
    {
        if (title is null)
        {
            return new(KegelCheckOutcome.NotChecked);
        }

        var normalized = Normalize(title);

        if (string.Equals(normalized, LibraryName, StringComparison.OrdinalIgnoreCase))
        {
            return new(KegelCheckOutcome.NotAPattern);
        }

        if (!normalized.EndsWith(TitleSuffix, StringComparison.OrdinalIgnoreCase))
        {
            return new(KegelCheckOutcome.NotChecked);
        }

        var kegelName = normalized[..^TitleSuffix.Length].Trim();

        if (kegelName.Length == 0)
        {
            return new(KegelCheckOutcome.NotAPattern);
        }

        return string.Equals(kegelName, Normalize(name), StringComparison.OrdinalIgnoreCase)
            ? new(KegelCheckOutcome.Matched, kegelName)
            : new(KegelCheckOutcome.NameMismatch, kegelName);
    }

    private static string Normalize(string value)
        => string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static async Task<string?> ReadTitleAsync(HttpContent content, CancellationToken cancellationToken)
    {
        await using var stream = await content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        var buffer = new char[4096];
        var page = new StringBuilder();
        int read;

        while (page.Length < MaxCharacters
            && (read = await reader.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
        {
            page.Append(buffer, 0, read);

            var match = TitleElement().Match(page.ToString());

            if (match.Success)
            {
                return WebUtility.HtmlDecode(match.Groups["title"].Value);
            }
        }

        return null;
    }

    [GeneratedRegex("<title[^>]*>(?<title>[^<]*)</title>", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TitleElement();
}

internal static partial class KegelPatternLibraryLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Kegel ID {KegelId} not checked: the site answered {StatusCode}.")]
    public static partial void LogKegelUnexpectedStatus(
        this ILogger<KegelPatternLibrary> logger, Guid kegelId, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Kegel ID {KegelId} not checked: the site could not be read.")]
    public static partial void LogKegelCheckFailed(
        this ILogger<KegelPatternLibrary> logger, Exception exception, Guid kegelId);
}
```

##### `API/Kegel/KegelConfiguration.cs`
```csharp
using System.Net;

using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

using Polly;

namespace Neba.Api.Kegel;

internal static class KegelConfiguration
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddKegelPatternLibrary()
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.Services
                .AddOptions<KegelSettings>()
                .Bind(builder.Configuration.GetSection(KegelSettings.SectionName))
                .Validate(settings => settings.BaseAddress is { IsAbsoluteUri: true }, "Kegel:BaseAddress is required.")
                .ValidateOnStart();

            var client = builder.Services
                .AddHttpClient<IKegelPatternLibrary, KegelPatternLibrary>((services, http) =>
                    http.BaseAddress = services.GetRequiredService<IOptions<KegelSettings>>().Value.BaseAddress)
                .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
                {
                    AllowAutoRedirect = false,
                    AutomaticDecompression = DecompressionMethods.All
                });

            // Replace the standard handler AddServiceDefaults adds. The API is marked experimental.
#pragma warning disable EXTEXP0001
            client.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
            client.AddStandardResilienceHandler(ConfigureResilience);

            return builder;
        }
    }

    private static void ConfigureResilience(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2.5);
        options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(7);
        options.Retry.MaxRetryAttempts = 2;
        options.Retry.Delay = TimeSpan.FromMilliseconds(500);
        options.Retry.BackoffType = DelayBackoffType.Constant;
        options.Retry.UseJitter = false;
        options.Retry.ShouldRetryAfterHeader = false;
        options.Retry.ShouldHandle = args => ValueTask.FromResult(
            HttpClientResiliencePredicates.IsTransient(args.Outcome)
            || (args.Outcome.Result is { } response && KegelPatternLibrary.IsMissing(response)));
    }
}
```

##### `API/InfrastructureConfiguration.cs`
Add `using Neba.Api.Kegel;` and, after `builder.AddAzureMaps();`, `builder.AddKegelPatternLibrary();`.

##### `API/appsettings.json` and `appsettings.Development.json`
```json
"Kegel": { "BaseAddress": "https://patternlibrary.kegel.net/", "Enabled": true },
```
```json
"Kegel:Enabled": false,
```

#### Contracts

##### `C/OilPatternInput.cs`
Move from `C/CreateOilPattern/`; namespace `Neba.Api.Contracts.OilPatterns`; content unchanged plus `<example>` tags. Fix `using` lines in `OilPatternPicker.razor`, its tests, `LanePatternTests.cs` and `CreateOilPatternRequestFactory.cs`.

##### `C/OilPatternKegelWarningResponse.cs`
```csharp
namespace Neba.Api.Contracts.OilPatterns;

/// <summary>Something staff should know about a saved Kegel ID.</summary>
public sealed record OilPatternKegelWarningResponse
{
    /// <summary>One of <see cref="OilPatternKegelWarningCodes"/>.</summary>
    /// <example>kegelNameMismatch</example>
    public required string Code { get; init; }

    /// <summary>Kegel's name for the pattern, on a name mismatch.</summary>
    /// <example>Dead Man's Curve V2</example>
    public string? KegelName { get; init; }
}
```

##### `C/OilPatternKegelWarningCodes.cs`
```csharp
namespace Neba.Api.Contracts.OilPatterns;

/// <summary>Codes of <see cref="OilPatternKegelWarningResponse"/>.</summary>
public static class OilPatternKegelWarningCodes
{
    /// <summary>Kegel could not be reached, so the ID was not checked.</summary>
    public const string NotChecked = "kegelNotChecked";

    /// <summary>Kegel names the pattern differently.</summary>
    public const string NameMismatch = "kegelNameMismatch";
}
```

##### `C/CreateOilPattern/CreatedOilPatternResponse.cs` (add)
```csharp
/// <summary>Warnings from the Kegel check. Empty when there are none.</summary>
public required IReadOnlyCollection<OilPatternKegelWarningResponse> Warnings { get; init; }
```

##### `C/UpdateOilPattern/UpdateOilPatternRequest.cs`
```csharp
namespace Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

/// <summary>Updates an oil pattern.</summary>
public sealed record UpdateOilPatternRequest
{
    /// <summary>The pattern's ID, from the route.</summary>
    /// <example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string OilPatternId { get; init; }

    /// <summary>The version read with the pattern.</summary>
    /// <example>731</example>
    public required uint Version { get; init; }

    /// <summary>The new details.</summary>
    public required OilPatternInput OilPattern { get; init; }
}
```

##### `C/UpdateOilPattern/UpdatedOilPatternResponse.cs`
```csharp
namespace Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

/// <summary>The result of updating an oil pattern.</summary>
public sealed record UpdatedOilPatternResponse
{
    /// <summary>Warnings from the Kegel check. Empty when there are none.</summary>
    public required IReadOnlyCollection<OilPatternKegelWarningResponse> Warnings { get; init; }
}
```

##### `C/GetOilPatternRecord/OilPatternRecordResponse.cs`
```csharp
namespace Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

/// <summary>One oil pattern, with the tournaments using it.</summary>
public sealed record OilPatternRecordResponse
{
    /// <summary>ID.</summary><example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string OilPatternId { get; init; }

    /// <summary>Name.</summary><example>Dead Man's Curve V2</example>
    public required string Name { get; init; }

    /// <summary>Length in feet.</summary><example>40</example>
    public required int Length { get; init; }

    /// <summary>Oil volume in mL.</summary><example>25.5</example>
    public required decimal Volume { get; init; }

    /// <summary>Left ratio.</summary><example>3.5</example>
    public required decimal LeftRatio { get; init; }

    /// <summary>Right ratio.</summary><example>3.5</example>
    public required decimal RightRatio { get; init; }

    /// <summary>Kegel library ID.</summary><example>fec2cae3-d052-ec11-8c62-000d3a5afd36</example>
    public Guid? KegelId { get; init; }

    /// <summary>Length category.</summary><example>Medium</example>
    public required string LengthCategory { get; init; }

    /// <summary>Ratio category.</summary><example>Sport</example>
    public required string RatioCategory { get; init; }

    /// <summary>Row version to send back on update.</summary><example>731</example>
    public required uint Version { get; init; }

    /// <summary>Tournaments using the pattern, newest first.</summary>
    public required IReadOnlyCollection<OilPatternTournamentResponse> Tournaments { get; init; }
}
```

##### `C/GetOilPatternRecord/OilPatternTournamentResponse.cs`
```csharp
namespace Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

/// <summary>A tournament using a pattern.</summary>
public sealed record OilPatternTournamentResponse
{
    /// <summary>ID.</summary><example>01J7ZK8X6ZQJ8V3F8N9T9C9R2E</example>
    public required string TournamentId { get; init; }

    /// <summary>Name.</summary><example>Spring Classic</example>
    public required string Name { get; init; }

    /// <summary>Season.</summary><example>2026 Season</example>
    public required string Season { get; init; }

    /// <summary>First day.</summary><example>2026-03-14</example>
    public required DateOnly StartDate { get; init; }

    /// <summary>Last day.</summary><example>2026-03-15</example>
    public required DateOnly EndDate { get; init; }
}
```

##### `C/IOilPatternsApi.cs` (add, with the matching `using` lines)
```csharp
/// <summary>Gets one oil pattern for staff. Requires OilPatterns.View.</summary>
[Get("/oil-patterns/{oilPatternId}")]
Task<IApiResponse<OilPatternRecordResponse>> GetOilPatternRecordAsync(
    string oilPatternId, CancellationToken cancellationToken = default);

/// <summary>Updates an oil pattern. Requires OilPatterns.Edit.</summary>
[Put("/oil-patterns/{oilPatternId}")]
Task<IApiResponse<UpdatedOilPatternResponse>> UpdateOilPatternAsync(
    string oilPatternId, [Body] UpdateOilPatternRequest request, CancellationToken cancellationToken = default);

/// <summary>Deletes an oil pattern no tournament uses. Requires OilPatterns.Delete.</summary>
[Delete("/oil-patterns/{oilPatternId}")]
Task<IApiResponse> DeleteOilPatternAsync(string oilPatternId, CancellationToken cancellationToken = default);
```

##### `src/Neba.Website.Server/Services/ApiServicesConfiguration.cs`
```csharp
// A resent create could add the pattern twice.
services.RegisterApiEndpoint<IOilPatternsApi>(resilience: DisableUnsafeRetries);
```

#### Shared by create and update

##### `T/OilPatternInputValidator.cs`
```csharp
using FluentValidation;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

internal sealed class OilPatternInputValidator : AbstractValidator<OilPatternInput>
{
    public OilPatternInputValidator()
    {
        RuleFor(p => p.Name)
            .NotEmpty().WithErrorCode("OilPatternInput.NameRequired").WithMessage("Name is required.")
            .MaximumLength(63).WithErrorCode("OilPatternInput.NameTooLong").WithMessage("Name must be 63 characters or fewer.");

        RuleFor(p => p.Length)
            .GreaterThan(0).WithErrorCode("OilPatternInput.LengthMustBePositive").WithMessage("Length must be greater than zero.")
            .LessThanOrEqualTo(OilPattern.MaxLength).WithErrorCode("OilPatternInput.LengthTooLong").WithMessage("Length must be 60 feet or less.");

        RuleFor(p => p.Volume)
            .GreaterThan(0).WithErrorCode("OilPatternInput.VolumeMustBePositive").WithMessage("Volume must be greater than zero.")
            .LessThan(OilPattern.VolumeLimit).WithErrorCode("OilPatternInput.VolumeTooLarge").WithMessage("Volume must be below 100 mL.")
            .Must(value => decimal.Round(value, 3) == value).WithErrorCode("OilPatternInput.VolumeTooPrecise").WithMessage("Volume allows 3 decimal places.");

        RuleFor(p => p.LeftRatio)
            .GreaterThanOrEqualTo(0).WithErrorCode("OilPatternInput.LeftRatioInvalid").WithMessage("Left ratio must not be negative.")
            .LessThan(OilPattern.RatioLimit).WithErrorCode("OilPatternInput.LeftRatioTooLarge").WithMessage("Left ratio must be below 100.")
            .Must(value => decimal.Round(value, 2) == value).WithErrorCode("OilPatternInput.LeftRatioTooPrecise").WithMessage("Left ratio allows 2 decimal places.");

        RuleFor(p => p.RightRatio)
            .GreaterThanOrEqualTo(0).WithErrorCode("OilPatternInput.RightRatioInvalid").WithMessage("Right ratio must not be negative.")
            .LessThan(OilPattern.RatioLimit).WithErrorCode("OilPatternInput.RightRatioTooLarge").WithMessage("Right ratio must be below 100.")
            .Must(value => decimal.Round(value, 2) == value).WithErrorCode("OilPatternInput.RightRatioTooPrecise").WithMessage("Right ratio allows 2 decimal places.");

        RuleFor(p => p.KegelId)
            .NotEqual(Guid.Empty).WithErrorCode("OilPatternInput.KegelIdEmpty").WithMessage("Kegel ID must not be empty.")
            .When(p => p.KegelId.HasValue);
    }
}
```

##### `T/KegelCheckResultMapping.cs`
```csharp
using ErrorOr;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Kegel;

namespace Neba.Api.Features.Tournaments;

internal static class KegelCheckResultMapping
{
    public static ErrorOr<IReadOnlyCollection<KegelWarning>> ToWarnings(this KegelCheckResult result)
        => result.Outcome switch
        {
            KegelCheckOutcome.NotFound => OilPatternErrors.KegelIdNotFound,
            KegelCheckOutcome.NotAPattern => OilPatternErrors.KegelIdNotAPattern,
            KegelCheckOutcome.NotChecked => new KegelWarning[] { new(OilPatternKegelWarningCodes.NotChecked) },
            KegelCheckOutcome.NameMismatch => new KegelWarning[] { new(OilPatternKegelWarningCodes.NameMismatch, result.KegelName) },
            _ => Array.Empty<KegelWarning>()
        };
}
```
If the implicit conversions to the `ErrorOr` interface type do not compile, use `ErrorOrFactory.From<IReadOnlyCollection<KegelWarning>>(...)` in those three arms.

#### Create

##### `T/CreateOilPattern/CreatedOilPattern.cs` (add)
```csharp
/// <summary>Gets the Kegel check warnings.</summary>
public required IReadOnlyCollection<KegelWarning> Warnings { get; init; }
```

##### `T/CreateOilPattern/CreateOilPatternCommandHandler.cs` (edits)
Add `IKegelPatternLibrary kegelPatternLibrary` to the constructor. After the `Create` error check:
```csharp
var oilPattern = oilPatternResult.Value;
IReadOnlyCollection<KegelWarning> warnings = [];

if (oilPattern.KegelId is { } kegelId)
{
    var check = (await kegelPatternLibrary.CheckAsync(kegelId, oilPattern.Name, cancellationToken)).ToWarnings();

    if (check.IsError)
    {
        return check.Errors;
    }

    warnings = check.Value;
}
```
Save as today; evict with `CancellationToken.None`; add `Warnings = warnings` to the result.

##### `T/CreateOilPattern/CreateOilPatternRequestValidator.cs`
```csharp
RuleFor(r => r.OilPattern)
    .NotNull().WithErrorCode("CreateOilPatternRequest.OilPatternRequired").WithMessage("Oil pattern is required.")
    .SetValidator(new OilPatternInputValidator());
```

##### `T/CreateOilPattern/CreateOilPatternEndpoint.cs` (edits)
```csharp
Policies(PermissionCatalog.CreateOilPatterns.PolicyName);
// Produces<CreatedOilPatternResponse>(StatusCodes.Status201Created) replaces the 200.

// in the response:
Warnings = [.. result.Value.Warnings.Select(warning => new OilPatternKegelWarningResponse
{
    Code = warning.Code,
    KegelName = warning.KegelName
})]

// replaces the comment and Send.OkAsync:
// Stryker disable once Statement
await Send.CreatedAtAsync(
    "GetOilPatternRecord",
    routeValues: new { oilPatternId = response.OilPatternId },
    responseBody: response,
    cancellation: ct);
```

##### `T/CreateOilPattern/CreateOilPatternSummary.cs` (edits)
Description ends "Requires the OilPatterns.Create permission."; `Response(200` becomes `Response(201`; example gets `Warnings = []`; 403 names `OilPatterns.Create`; 422 reads "A value breaks a domain rule, or the Kegel ID does not open a pattern."; 400 adds "too large".

#### Update

##### `T/UpdateOilPattern/UpdateOilPatternCommand.cs`
```csharp
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed record UpdateOilPatternCommand : ICommand<UpdatedOilPattern>
{
    public required OilPatternId OilPatternId { get; init; }
    public required uint Version { get; init; }
    public required string Name { get; init; }
    public required int Length { get; init; }
    public required decimal Volume { get; init; }
    public required decimal LeftRatio { get; init; }
    public required decimal RightRatio { get; init; }
    public Guid? KegelId { get; init; }
}
```

##### `T/UpdateOilPattern/UpdatedOilPattern.cs`
```csharp
using Neba.Api.Kegel;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed record UpdatedOilPattern
{
    public required IReadOnlyCollection<KegelWarning> Warnings { get; init; }
}
```

##### `T/UpdateOilPattern/UpdateOilPatternCommandHandler.cs`
```csharp
using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Kegel;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed class UpdateOilPatternCommandHandler(
    AppDbContext appDbContext,
    IKegelPatternLibrary kegelPatternLibrary,
    IFusionCache cache,
    ILogger<UpdateOilPatternCommandHandler> logger)
    : ICommandHandler<UpdateOilPatternCommand, UpdatedOilPattern>
{
    public async Task<ErrorOr<UpdatedOilPattern>> HandleAsync(
        UpdateOilPatternCommand command, CancellationToken cancellationToken)
    {
        var oilPattern = await appDbContext.OilPatterns
            .SingleOrDefaultAsync(p => p.Id == command.OilPatternId, cancellationToken);

        if (oilPattern is null)
        {
            return OilPatternErrors.NotFound(command.OilPatternId);
        }

        if (oilPattern.Version != command.Version)
        {
            return OilPatternErrors.ConcurrentChange;
        }

        var checkKegel = command.KegelId != oilPattern.KegelId
            || !string.Equals(command.Name, oilPattern.Name, StringComparison.Ordinal);

        var updated = oilPattern.Update(
            command.Name, command.Length, command.Volume, command.LeftRatio, command.RightRatio, command.KegelId);

        if (updated.IsError)
        {
            return updated.Errors;
        }

        IReadOnlyCollection<KegelWarning> warnings = [];

        if (checkKegel && command.KegelId is { } kegelId)
        {
            var check = (await kegelPatternLibrary.CheckAsync(kegelId, command.Name, cancellationToken)).ToWarnings();

            if (check.IsError)
            {
                return check.Errors;
            }

            warnings = check.Value;
        }

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogOilPatternChangedDuringUpdate(exception, command.OilPatternId);
            return OilPatternErrors.ConcurrentChange;
        }
        catch (UniqueConstraintException exception) when (exception.ConstraintProperties.Contains(nameof(OilPattern.KegelId)))
        {
            logger.LogKegelIdTaken(exception, command.KegelId!.Value);
            return OilPatternErrors.KegelIdAlreadyExists(command.KegelId.Value);
        }

        var uses = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.OilPatterns.Any(p => p.OilPatternId == command.OilPatternId))
            .Select(t => new { t.Id, t.SeasonId })
            .ToListAsync(CancellationToken.None);

        await cache.RemoveByTagAsync("neba:oil-patterns", token: CancellationToken.None);

        var tags = uses
            .SelectMany(use => new[] { $"neba:tournaments:{use.Id}", $"neba:tournaments:{use.SeasonId}" })
            .Distinct();

        foreach (var tag in tags)
        {
            await cache.RemoveByTagAsync(tag, token: CancellationToken.None);
        }

        return new UpdatedOilPattern { Warnings = warnings };
    }
}

internal static partial class UpdateOilPatternLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern {OilPatternId} changed while it was being saved.")]
    public static partial void LogOilPatternChangedDuringUpdate(
        this ILogger<UpdateOilPatternCommandHandler> logger, Exception exception, OilPatternId oilPatternId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern not updated: Kegel ID {KegelId} already exists.")]
    public static partial void LogKegelIdTaken(
        this ILogger<UpdateOilPatternCommandHandler> logger, Exception exception, Guid kegelId);
}
```

##### `T/UpdateOilPattern/UpdateOilPatternRequestValidator.cs`
```csharp
using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed class UpdateOilPatternRequestValidator : Validator<UpdateOilPatternRequest>
{
    public UpdateOilPatternRequestValidator()
    {
        RuleFor(r => r.OilPatternId)
            .NotEmpty().WithErrorCode("UpdateOilPatternRequest.IdRequired").WithMessage("Oil pattern ID is required.")
            .Length(26).WithErrorCode("UpdateOilPatternRequest.IdInvalidLength").WithMessage("Oil pattern ID must be a 26-character ULID.");

        RuleFor(r => r.OilPattern)
            .NotNull().WithErrorCode("UpdateOilPatternRequest.OilPatternRequired").WithMessage("Oil pattern is required.")
            .SetValidator(new OilPatternInputValidator());
    }
}
```

##### `T/UpdateOilPattern/UpdateOilPatternEndpoint.cs`
```csharp
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed class UpdateOilPatternEndpoint(
    Messaging.ICommandHandler<UpdateOilPatternCommand, UpdatedOilPattern> commandHandler)
    : Endpoint<UpdateOilPatternRequest, UpdatedOilPatternResponse>
{
    public override void Configure()
    {
        Put("{oilPatternId}");
        Group<OilPatternsEndpointGroup>();

        Options(options => options
            .WithVersionSet("OilPatterns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditOilPatterns.PolicyName);

        Description(description => description
            .WithName("UpdateOilPattern")
            .WithTags("Admin")
            .Produces<UpdatedOilPatternResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(UpdateOilPatternRequest req, CancellationToken ct)
    {
        var input = req.OilPattern;

        var result = await commandHandler.HandleAsync(
            new UpdateOilPatternCommand
            {
                OilPatternId = new OilPatternId(req.OilPatternId),
                Version = req.Version,
                Name = input.Name,
                Length = input.Length,
                Volume = input.Volume,
                LeftRatio = input.LeftRatio,
                RightRatio = input.RightRatio,
                KegelId = input.KegelId
            }, ct);

        if (result.IsError)
        {
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                await Send.NotFoundAsync(ct);
                // Stryker disable once Statement
                return;
            }

            foreach (var error in result.Errors)
            {
                AddError(error.Description);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.Conflict
                    ? StatusCodes.Status409Conflict
                    : StatusCodes.Status422UnprocessableEntity,
                ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(new UpdatedOilPatternResponse
        {
            Warnings = [.. result.Value.Warnings.Select(warning => new OilPatternKegelWarningResponse
            {
                Code = warning.Code,
                KegelName = warning.KegelName
            })]
        }, ct);
    }
}
```

##### `T/UpdateOilPattern/UpdateOilPatternSummary.cs`
```csharp
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed class UpdateOilPatternSummary : Summary<UpdateOilPatternEndpoint>
{
    public UpdateOilPatternSummary()
    {
        Summary = "Updates an oil pattern.";
        Description = "Changes a pattern, including one in use. The Kegel ID is checked when it or the name changes. Requires the OilPatterns.Edit permission.";

        Response(200, "Saved.", contentType: MediaTypeNames.Application.Json,
            example: new UpdatedOilPatternResponse { Warnings = [] });
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the OilPatterns.Edit permission.");
        Response(404, "No such pattern.");
        Response(409, "The pattern changed since it was opened, or the Kegel ID is taken.");
        Response(422, "A value breaks a domain rule, or the Kegel ID does not open a pattern.");
    }
}
```

#### Delete

##### `T/DeleteOilPattern/DeleteOilPatternCommand.cs`
```csharp
using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed record DeleteOilPatternCommand : ICommand<Deleted>
{
    public required OilPatternId OilPatternId { get; init; }
}
```

##### `T/DeleteOilPattern/DeleteOilPatternCommandHandler.cs`
```csharp
using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternCommandHandler(
    AppDbContext appDbContext,
    IFusionCache cache,
    ILogger<DeleteOilPatternCommandHandler> logger)
    : ICommandHandler<DeleteOilPatternCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(DeleteOilPatternCommand command, CancellationToken cancellationToken)
    {
        var oilPattern = await appDbContext.OilPatterns
            .SingleOrDefaultAsync(p => p.Id == command.OilPatternId, cancellationToken);

        if (oilPattern is null)
        {
            return Result.Deleted;
        }

        var canDelete = oilPattern.EnsureCanDelete(await TournamentNamesAsync(command.OilPatternId, cancellationToken));

        if (canDelete.IsError)
        {
            return canDelete.Errors;
        }

        appDbContext.OilPatterns.Remove(oilPattern);

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (ReferenceConstraintException exception)
        {
            // A tournament took the pattern after the check above.
            logger.LogOilPatternTakenDuringDelete(exception, command.OilPatternId);
            return OilPatternErrors.InUse(await TournamentNamesAsync(command.OilPatternId, cancellationToken));
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogOilPatternChangedDuringDelete(exception, command.OilPatternId);

            if (await appDbContext.OilPatterns.AnyAsync(p => p.Id == command.OilPatternId, cancellationToken))
            {
                return OilPatternErrors.ConcurrentChange;
            }

            return Result.Deleted;
        }

        await cache.RemoveByTagAsync("neba:oil-patterns", token: CancellationToken.None);

        return Result.Deleted;
    }

    private async Task<List<string>> TournamentNamesAsync(OilPatternId id, CancellationToken cancellationToken)
        => await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.OilPatterns.Any(p => p.OilPatternId == id))
            .OrderByDescending(t => t.StartDate)
            .Select(t => t.Name)
            .ToListAsync(cancellationToken);
}

internal static partial class DeleteOilPatternLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern {OilPatternId} was taken by a tournament while being deleted.")]
    public static partial void LogOilPatternTakenDuringDelete(
        this ILogger<DeleteOilPatternCommandHandler> logger, Exception exception, OilPatternId oilPatternId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern {OilPatternId} changed while being deleted.")]
    public static partial void LogOilPatternChangedDuringDelete(
        this ILogger<DeleteOilPatternCommandHandler> logger, Exception exception, OilPatternId oilPatternId);
}
```

##### `T/DeleteOilPattern/` request, validator, endpoint, summary
```csharp
// DeleteOilPatternRequest.cs
using FastEndpoints;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternRequest
{
    [BindFrom("oilPatternId")]
    public string OilPatternId { get; set; } = string.Empty;
}

// DeleteOilPatternRequestValidator.cs
using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternRequestValidator : Validator<DeleteOilPatternRequest>
{
    public DeleteOilPatternRequestValidator()
    {
        RuleFor(r => r.OilPatternId)
            .NotEmpty().WithErrorCode("DeleteOilPatternRequest.IdRequired").WithMessage("Oil pattern ID is required.")
            .Length(26).WithErrorCode("DeleteOilPatternRequest.IdInvalidLength").WithMessage("Oil pattern ID must be a 26-character ULID.");
    }
}

// DeleteOilPatternEndpoint.cs
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternEndpoint(
    Messaging.ICommandHandler<DeleteOilPatternCommand, Deleted> commandHandler)
    : Endpoint<DeleteOilPatternRequest>
{
    public override void Configure()
    {
        Delete("{oilPatternId}");
        Group<OilPatternsEndpointGroup>();

        Options(options => options
            .WithVersionSet("OilPatterns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.DeleteOilPatterns.PolicyName);

        Description(description => description
            .WithName("DeleteOilPattern")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(DeleteOilPatternRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new DeleteOilPatternCommand { OilPatternId = new OilPatternId(req.OilPatternId) }, ct);

        if (result.IsError)
        {
            AddError(result.FirstError.Description);
            await Send.ErrorsAsync(StatusCodes.Status409Conflict, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}

// DeleteOilPatternSummary.cs
using FastEndpoints;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed class DeleteOilPatternSummary : Summary<DeleteOilPatternEndpoint>
{
    public DeleteOilPatternSummary()
    {
        Summary = "Deletes an oil pattern.";
        Description = "Deletes a pattern no tournament uses. Requires the OilPatterns.Delete permission.";

        Response(204, "Deleted, or no pattern had this ID.");
        Response(400, "The ID is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the OilPatterns.Delete permission.");
        Response(409, "Tournaments use the pattern, or it changed during the delete.");
    }
}
```

#### Get one record

```csharp
// GetOilPatternRecordRequest.cs
using FastEndpoints;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordRequest
{
    [BindFrom("oilPatternId")]
    public string OilPatternId { get; set; } = string.Empty;
}

// GetOilPatternRecordRequestValidator.cs
using FastEndpoints;

using FluentValidation;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordRequestValidator : Validator<GetOilPatternRecordRequest>
{
    public GetOilPatternRecordRequestValidator()
    {
        RuleFor(r => r.OilPatternId)
            .NotEmpty().WithErrorCode("GetOilPatternRecordRequest.IdRequired").WithMessage("Oil pattern ID is required.")
            .Length(26).WithErrorCode("GetOilPatternRecordRequest.IdInvalidLength").WithMessage("Oil pattern ID must be a 26-character ULID.");
    }
}

// GetOilPatternRecordEndpoint.cs
using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordEndpoint(
    IQueryHandler<GetOilPatternRecordQuery, ErrorOr<OilPatternRecordDto>> queryHandler)
    : Endpoint<GetOilPatternRecordRequest, OilPatternRecordResponse>
{
    public override void Configure()
    {
        Get("{oilPatternId}");
        Group<OilPatternsEndpointGroup>();

        Options(options => options
            .WithVersionSet("OilPatterns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewOilPatterns.PolicyName);
        PreProcessor<NoStorePreProcessor<GetOilPatternRecordRequest>>();

        Description(description => description
            .WithName("GetOilPatternRecord")
            .WithTags("Admin")
            .Produces<OilPatternRecordResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetOilPatternRecordRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetOilPatternRecordQuery { OilPatternId = new OilPatternId(req.OilPatternId) }, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new OilPatternRecordResponse
        {
            OilPatternId = dto.Id.Value.ToString(),
            Name = dto.Name,
            Length = dto.Length,
            Volume = dto.Volume,
            LeftRatio = dto.LeftRatio,
            RightRatio = dto.RightRatio,
            KegelId = dto.KegelId,
            LengthCategory = dto.LengthCategory,
            RatioCategory = dto.RatioCategory,
            Version = dto.Version,
            Tournaments = [.. dto.Tournaments.Select(tournament => new OilPatternTournamentResponse
            {
                TournamentId = tournament.Id.Value.ToString(),
                Name = tournament.Name,
                Season = tournament.Season,
                StartDate = tournament.StartDate,
                EndDate = tournament.EndDate
            })]
        }, ct);
    }
}

// GetOilPatternRecordSummary.cs
using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed class GetOilPatternRecordSummary : Summary<GetOilPatternRecordEndpoint>
{
    public GetOilPatternRecordSummary()
    {
        Summary = "Gets one oil pattern for staff.";
        Description = "Returns a pattern and the tournaments using it, revealed or not. Requires the OilPatterns.View permission.";

        ExampleRequest = new GetOilPatternRecordRequest { OilPatternId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E" };

        Response(200, "The pattern.", contentType: MediaTypeNames.Application.Json,
            example: new OilPatternRecordResponse
            {
                OilPatternId = "01J7ZK8X6ZQJ8V3F8N9T9C9R2E",
                Name = "Dead Man's Curve V2",
                Length = 40,
                Volume = 25.5m,
                LeftRatio = 3.5m,
                RightRatio = 3.5m,
                LengthCategory = "Medium",
                RatioCategory = "Sport",
                Version = 731,
                Tournaments = []
            });
        Response(400, "The ID is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the OilPatterns.View permission.");
        Response(404, "No such pattern.");
    }
}
```

#### Set pattern

##### `T/SetTournamentOilPattern/SetTournamentOilPatternCommandHandler.cs`
Add `using EntityFramework.Exceptions.Common;`.
```csharp
try
{
    await appDbContext.SaveChangesAsync(cancellationToken);
}
catch (ReferenceConstraintException exception)
{
    // The pattern was deleted after the check above.
    logger.LogOilPatternGoneDuringSet(exception, tournament.Id, command.OilPatternId);
    return TournamentErrors.OilPatternNotFound(command.OilPatternId);
}
```
```csharp
[LoggerMessage(Level = LogLevel.Information, Message = "Oil pattern {OilPatternId} was deleted while being set on tournament {TournamentId}.")]
public static partial void LogOilPatternGoneDuringSet(
    this ILogger<SetTournamentOilPatternCommandHandler> logger, Exception exception, TournamentId tournamentId, OilPatternId oilPatternId);
```
`OilPatternNotFound` is already a Conflict, so the endpoint returns 409 unchanged.

#### Security

##### `src/Neba.Api.Contracts/Security/Permission.cs` (new region after Memberships)
```csharp
#region Oil Patterns

/// <summary>Permission to view the oil pattern library. Held by Admin, Webmaster, Manager and Tournament Director.</summary>
public static readonly Permissions ViewOilPatterns = new("OilPatterns.View", "View Oil Patterns");

/// <summary>Permission to add an oil pattern. Held by Admin, Webmaster, Manager and Tournament Director.</summary>
public static readonly Permissions CreateOilPatterns = new("OilPatterns.Create", "Create Oil Patterns");

/// <summary>Permission to edit an oil pattern. Held by Admin, Webmaster, Manager and Tournament Director.</summary>
public static readonly Permissions EditOilPatterns = new("OilPatterns.Edit", "Edit Oil Patterns");

/// <summary>Permission to delete an unused oil pattern. Held by Admin, Webmaster, Manager and Tournament Director.</summary>
public static readonly Permissions DeleteOilPatterns = new("OilPatterns.Delete", "Delete Oil Patterns");

#endregion
```

##### `API/Security/Infrastructure/SecurityRoleSeeder.cs`
Add to Webmaster, Manager and Tournament Director:
```csharp
Permissions.ViewOilPatterns,
Permissions.CreateOilPatterns,
Permissions.EditOilPatterns,
Permissions.DeleteOilPatterns,
```
Add to Manager only: `Permissions.SetLanePattern,` after `Permissions.ManageTournamentStatus,`.

##### `docs/go-live/v1.6.0.md`
Replace the Managers line with:
```markdown
- [ ] After the deploy: tell Managers, Tournament Directors and Webmasters to sign in again to get the
      `OilPatterns.*` permissions; Managers also get `Tournaments.SetLanePattern` and see patterns before their reveal.
```

Also add to `docs/go-live/v1.6.0.md`, under the same heading:

```markdown
- [ ] Before the deploy: list patterns outside the new limits and correct them, or they cannot be edited.
      `SELECT name, length, volume, left_ratio, right_ratio FROM app.oil_patterns WHERE length > 60 OR volume >= 100 OR left_ratio >= 100 OR right_ratio >= 100;`
```

#### TestFactory signatures

Each gets `Create(...)` with nullable parameters and `Bogus(int count, int? seed = null)`.

`tests/Neba.TestFactory/Tournaments/`
```csharp
OilPatternFactory.Create(OilPatternId? id, string? name, int? length, decimal? volume, decimal? leftRatio, decimal? rightRatio, Guid? kegelId, uint? version)
CreatedOilPatternFactory.Create(..existing.., IReadOnlyCollection<KegelWarning>? warnings)
UpdatedOilPatternFactory.Create(IReadOnlyCollection<KegelWarning>? warnings)
KegelWarningFactory.Create(string? code, string? kegelName)
KegelCheckResultFactory.Create(KegelCheckOutcome? outcome, string? kegelName)
OilPatternRecordDtoFactory.Create(OilPatternId? id, string? name, int? length, decimal? volume, decimal? leftRatio, decimal? rightRatio, Guid? kegelId, string? lengthCategory, string? ratioCategory, uint? version, IReadOnlyCollection<OilPatternTournamentDto>? tournaments)
OilPatternTournamentDtoFactory.Create(TournamentId? id, string? name, string? season, DateOnly? startDate, DateOnly? endDate)
```
`tests/Neba.TestFactory/OilPatterns/`
```csharp
OilPatternInputFactory.Create(string? name, int? length, decimal? volume, decimal? leftRatio, decimal? rightRatio, Guid? kegelId)
CreatedOilPatternResponseFactory.Create(..existing.., IReadOnlyCollection<OilPatternKegelWarningResponse>? warnings)
UpdateOilPatternRequestFactory.Create(string? oilPatternId, uint? version, OilPatternInput? oilPattern)
UpdatedOilPatternResponseFactory.Create(IReadOnlyCollection<OilPatternKegelWarningResponse>? warnings)
OilPatternKegelWarningResponseFactory.Create(string? code, string? kegelName)
OilPatternRecordResponseFactory.Create(..same fields as the record DTO.., IReadOnlyCollection<OilPatternTournamentResponse>? tournaments)
OilPatternTournamentResponseFactory.Create(string? tournamentId, string? name, string? season, DateOnly? startDate, DateOnly? endDate)
```

#### Tests (one line per class)

- `OilPatternTests`: create and update bounds at each edge, update changes every field, delete guard.
- `OilPatternInputValidatorTests`: each rule, decimal limits, empty Kegel ID.
- `KegelPatternLibraryTests`: each outcome with the real `Dead Man&#x27;s Curve V2` title, retry then success, 302 not followed, disabled, caller cancellation is rethrown.
- `CreateOilPatternCommandHandlerTests`: warnings, refusal saves nothing, no call without an ID.
- `UpdateOilPatternCommandHandlerTests` (integration): stale version, duplicate ID, check only on ID or name change, tags evicted.
- `DeleteOilPatternCommandHandlerTests` (integration): missing, in use, foreign key refusal, concurrent change.
- `GetOilPatternRecordQueryHandlerTests`: tournament order, unused, missing.
- `SetTournamentOilPatternCommandHandlerTests`: pattern deleted mid-save.
- `CreateOilPatternEndpointTests`: 201, location, warnings, 409, 422.
- `UpdateOilPatternEndpointTests`: 200, 404, 409, 422.
- `DeleteOilPatternEndpointTests`: 204, 409.
- `GetOilPatternRecordEndpointTests`: mapping, 404.
- Three `*RequestValidatorTests`: ID length, ranges.
- Four `*SummaryTests`: text and response codes.
- Four `*EndpointAuthorizationTests`: each policy.
- `PermissionsTests`: the four values.
- `SecurityRoleSeederTests`: the three "exactly these" role tests, plus an oil pattern theory.
- `CreateOilPatternRequestValidatorTests`: new error codes.

E2E mock (`tests/e2e/mock-api/mock-api-server.ts`): `warnings` and 201 on create, plus the three new routes.

### Phase 1 notes

- A single user denied `SetLanePattern` but holding `OilPatterns.View` would still see unrevealed uses. Accepted: the
  decision covers roles.
- No legacy sync writes patterns. `data-migration/Website Port.linq` is a one-off that wipes them; do not rerun it.
- The library list uses the public `GET /oil-patterns` (`ListOilPatterns`), unchanged: every pattern, ordered by name,
  cached, and evicted on create, update and delete.
- Real Kegel page checked 2026-12-22:
  `https://patternlibrary.kegel.net/pattern/fec2cae3-d052-ec11-8c62-000d3a5afd36` answers 200, no redirect, title
  `Dead Man&#x27;s Curve V2 | Kegel Pattern Library` (about 280 KB). An unknown ID answers `302` to `/404`.
- **Not checked, confirm while building:** EF
  translation of the record projection; existing rows against
  the new bounds (the `postgres` server was not reachable); website tests that assume Managers lack `SetLanePattern`.
- The set-pattern catch is unfiltered, so a tournament deleted mid-save would also read "pattern not found".
- The quick add ignores `Warnings` until commit 10.
- The PR's base is `release/v1.6.0`.

## Phase 2: UI

*(Code draft confirmed 2026-12-22. Nothing compiled or viewed.)* Paths are under `src/Neba.Website.Server/` unless they
start otherwise. `Records/` = `Management/Seasons/OilPatterns/`. The mockups below are the source of truth for layout.
`OilPatternsModule` is registered above the Tax Reporting modules, so `Seasons` sits above Tax Reporting.

### Mockups

In `docs/plans/mockups/oil-pattern-library/` (open in a browser; approved 2026-12-22 with `list-2.html`).

| File | Shows |
| --- | --- |
| `list-2.html` | **The list to build:** filters across the top, lane strips, sortable headers |
| `add.html` | Add page, with each Kegel answer selectable |
| `pattern.html` | Pattern page: used-by list, blocked and allowed delete, stale save, view only |

The quick add on the Lane Pattern page reuses the add page's fields, so it has no mockup of its own.

### UI layer

#### Module and registration

##### `Management/ManagementGroups.cs` (add after `Bowlers`)
```csharp
public const string Seasons = "Seasons";
```

##### `Records/OilPatternsModule.cs`
```csharp
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Seasons.OilPatterns;

internal static class OilPatternsModule
{
    public const string Route = "/management/oil-patterns";
    public const string NewRoute = Route + "/new";
    public const string Policy = "Permission:OilPatterns.View";
    public const string CreatePolicy = "Permission:OilPatterns.Create";

    public static readonly ManagementModule Module = new()
    {
        Name = "Oil Patterns",
        Group = ManagementGroups.Seasons,
        Route = Route,
        Icon = "water_drop",
        Permission = Permissions.ViewOilPatterns,
    };

    public static string RecordHref(string oilPatternId) => Route + "/" + Uri.EscapeDataString(oilPatternId);
}
```

##### `Management/ManagementModuleCatalog.cs`
```csharp
BowlerAddressesModule.Module, MembershipModule.Module, BowlingCentersModule.Module, OilPatternsModule.Module,
TaxEarningsModule.Module, TaxPayModule.Module,
```
Add `using Neba.Website.Server.Management.Seasons.OilPatterns;`.

##### `Program.cs` (beside `ToastService`, line 48)
```csharp
builder.Services.AddScoped<Neba.Website.Server.Tournaments.OilPatternWarningHandoff>();
```

#### Shared pieces

##### `Tournaments/OilPatternWarningHandoff.cs`
```csharp
using Neba.Api.Contracts.OilPatterns;

namespace Neba.Website.Server.Tournaments;

/// <summary>Carries Kegel warnings from the add page to the new pattern's page, once.</summary>
internal sealed class OilPatternWarningHandoff
{
    private (string Id, IReadOnlyCollection<OilPatternKegelWarningResponse> Warnings)? _held;

    public void Hold(string oilPatternId, IReadOnlyCollection<OilPatternKegelWarningResponse> warnings)
        => _held = (oilPatternId, warnings);

    public IReadOnlyCollection<OilPatternKegelWarningResponse> Take(string oilPatternId)
    {
        if (_held is not { } held || held.Id != oilPatternId)
        {
            return [];
        }

        _held = null;
        return held.Warnings;
    }
}
```

##### `Tournaments/KegelPatternLink.cs`
```csharp
namespace Neba.Website.Server.Tournaments;

internal static class KegelPatternLink
{
    private const string Host = "patternlibrary.kegel.net";

    public static string For(Guid kegelId) => "https://" + Host + "/pattern/" + kegelId;

    /// <summary>Reads an ID, or a pasted library address.</summary>
    public static bool TryReadId(string text, out Guid kegelId)
    {
        var value = text.Trim();

        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Host.Equals(Host, StringComparison.OrdinalIgnoreCase))
        {
            var parts = uri.AbsolutePath.Trim('/').Split('/');
            value = parts is ["pattern", var id] ? id : string.Empty;
        }

        return Guid.TryParse(value, out kegelId) && kegelId != Guid.Empty;
    }
}
```

##### `Tournaments/PatternCard.razor`
```razor
<a href="@KegelPatternLink.For(kegelId)" target="_blank" rel="noopener noreferrer">
```

##### `Tournaments/OilPatternFormModel.cs`
```csharp
using System.ComponentModel.DataAnnotations;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;

namespace Neba.Website.Server.Tournaments;

/// <summary>The oil pattern fields as typed.</summary>
public sealed class OilPatternFormModel
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(63, ErrorMessage = "Name must be 63 characters or fewer.")]
    public string Name { get; set; } = string.Empty;

    [KegelId]
    public string? KegelId { get; set; }

    [Required(ErrorMessage = "Distance is required.")]
    [Range(1, 60, ErrorMessage = "Distance must be 1 to 60 feet.")]
    public int? Length { get; set; }

    [Required(ErrorMessage = "Volume is required.")]
    [Range(typeof(decimal), "0", "100", MinimumIsExclusive = true, MaximumIsExclusive = true,
        ParseLimitsInInvariantCulture = true, ErrorMessage = "Volume must be above 0 and below 100 mL.")]
    [DecimalPlaces(3, ErrorMessage = "Volume allows 3 decimal places.")]
    public decimal? Volume { get; set; }

    [Required(ErrorMessage = "Left ratio is required.")]
    [Range(typeof(decimal), "0", "100", MaximumIsExclusive = true, ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Left ratio must be 0 or more and below 100.")]
    [DecimalPlaces(2, ErrorMessage = "Left ratio allows 2 decimal places.")]
    public decimal? LeftRatio { get; set; }

    [Required(ErrorMessage = "Right ratio is required.")]
    [Range(typeof(decimal), "0", "100", MaximumIsExclusive = true, ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Right ratio must be 0 or more and below 100.")]
    [DecimalPlaces(2, ErrorMessage = "Right ratio allows 2 decimal places.")]
    public decimal? RightRatio { get; set; }

    public bool HasEntry
        => !string.IsNullOrWhiteSpace(Name) || !string.IsNullOrWhiteSpace(KegelId)
            || Length is not null || Volume is not null || LeftRatio is not null || RightRatio is not null;

    public static OilPatternFormModel From(OilPatternRecordResponse record)
        => new()
        {
            Name = record.Name,
            KegelId = record.KegelId?.ToString(),
            Length = record.Length,
            Volume = record.Volume,
            LeftRatio = record.LeftRatio,
            RightRatio = record.RightRatio,
        };

    /// <summary>Call only on a valid model.</summary>
    public OilPatternInput ToInput()
        => new()
        {
            Name = Name.Trim(),
            KegelId = KegelId is { } text && KegelPatternLink.TryReadId(text, out var id) ? id : null,
            Length = Length!.Value,
            Volume = Volume!.Value,
            LeftRatio = LeftRatio!.Value,
            RightRatio = RightRatio!.Value,
        };
}

[AttributeUsage(AttributeTargets.Property)]
internal sealed class KegelIdAttribute : ValidationAttribute
{
    public KegelIdAttribute()
        : base("Enter the Kegel ID or the pattern's Kegel link, or leave it blank.")
    {
    }

    public override bool IsValid(object? value)
        => value is not string text || string.IsNullOrWhiteSpace(text) || KegelPatternLink.TryReadId(text, out _);
}

[AttributeUsage(AttributeTargets.Property)]
internal sealed class DecimalPlacesAttribute(int places) : ValidationAttribute
{
    public int Places { get; } = places;

    public override bool IsValid(object? value)
        => value is not decimal number || decimal.Round(number, Places) == number;
}
```

##### `Tournaments/OilPatternFields.razor`
```razor
<div class="fields">
    <div class="wide">
        <FormLabel TargetId="@(IdPrefix + "-name")" For="@(() => Model.Name)">Name</FormLabel>
        <InputText id="@(IdPrefix + "-name")" class="neba-input" maxlength="63" @bind-Value="Model.Name" />
        <ValidationMessage For="@(() => Model.Name)" />
    </div>
    <div class="wide">
        <label for="@(IdPrefix + "-kegel")" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Kegel ID</label>
        <InputText id="@(IdPrefix + "-kegel")" class="neba-input" aria-describedby="@(IdPrefix + "-kegel-hint")" @bind-Value="Model.KegelId" />
        <small id="@(IdPrefix + "-kegel-hint")">Paste the ID or the pattern's Kegel link.</small>
        <ValidationMessage For="@(() => Model.KegelId)" />
    </div>
    <div>
        <FormLabel TargetId="@(IdPrefix + "-length")" For="@(() => Model.Length)">Distance (ft)</FormLabel>
        <InputNumber id="@(IdPrefix + "-length")" class="neba-input" @bind-Value="Model.Length" />
        <ValidationMessage For="@(() => Model.Length)" />
    </div>
    <div>
        <FormLabel TargetId="@(IdPrefix + "-volume")" For="@(() => Model.Volume)">Volume (mL)</FormLabel>
        <InputNumber id="@(IdPrefix + "-volume")" class="neba-input" @bind-Value="Model.Volume" />
        <ValidationMessage For="@(() => Model.Volume)" />
    </div>
    <div class="spacer"></div>
    <div>
        <FormLabel TargetId="@(IdPrefix + "-left")" For="@(() => Model.LeftRatio)">Left ratio</FormLabel>
        <InputNumber id="@(IdPrefix + "-left")" class="neba-input" @bind-Value="Model.LeftRatio" />
        <ValidationMessage For="@(() => Model.LeftRatio)" />
    </div>
    <div>
        <FormLabel TargetId="@(IdPrefix + "-right")" For="@(() => Model.RightRatio)">Right ratio</FormLabel>
        <InputNumber id="@(IdPrefix + "-right")" class="neba-input" @bind-Value="Model.RightRatio" />
        <ValidationMessage For="@(() => Model.RightRatio)" />
    </div>
</div>

@code {
    [Parameter, EditorRequired]
    public OilPatternFormModel Model { get; set; } = default!;

    [Parameter]
    public string IdPrefix { get; set; } = "pattern";
}
```

##### `Tournaments/OilPatternFields.razor.css`
```css
.fields { display: grid; grid-template-columns: repeat(6, minmax(0, 1fr)); gap: 0.875rem; }
.fields > div { grid-column: span 2; }
.fields > .wide { grid-column: span 3; }
.fields small { color: var(--neba-text-muted); font-size: 0.78rem; }
@media (max-width: 600px) {
    .fields > .wide { grid-column: span 6; }
    .fields > div:not(.wide) { grid-column: span 3; }
    .fields > .spacer { display: none; }
}
```

##### `Tournaments/OilPatternKegelWarnings.razor`
```razor
@using Neba.Api.Contracts.OilPatterns

@foreach (var warning in Warnings)
{
    <div class="mgmt-note mgmt-note-warn" role="status">
        <span>
            @if (warning.Code == OilPatternKegelWarningCodes.NameMismatch)
            {
                <strong>Saved, but check the name.</strong> <text>Kegel lists this pattern as '@warning.KegelName'.</text>
            }
            else
            {
                <strong>Saved, but the Kegel ID was not checked.</strong> <text>Kegel's site did not answer.</text>
            }
        </span>
    </div>
}

@code {
    [Parameter, EditorRequired]
    public IReadOnlyCollection<OilPatternKegelWarningResponse> Warnings { get; set; } = [];
}
```

#### Components

##### `Components/SortableHeader.razor`
```razor
<th scope="col" class="@Class" aria-sort="@AriaSort">
    <button type="button" class="sort" @onclick="OnSort">@Text</button>
</th>

@code {
    [Parameter, EditorRequired] public string Text { get; set; } = string.Empty;
    [Parameter, EditorRequired] public EventCallback OnSort { get; set; }
    [Parameter] public bool IsActive { get; set; }
    [Parameter] public bool Descending { get; set; }
    [Parameter] public string? Class { get; set; }

    private string AriaSort
    {
        get
        {
            if (!IsActive)
            {
                return "none";
            }

            return Descending ? "descending" : "ascending";
        }
    }
}
```

##### `Components/SortableHeader.razor.css`
```css
.sort { border: 0; background: none; padding: 0; font: inherit; color: inherit; text-transform: inherit; cursor: pointer; }
.sort::after { content: "\2195" / ""; opacity: 0.35; margin-left: 0.3rem; }
th[aria-sort="ascending"] .sort::after { content: "\2191" / ""; opacity: 1; }
th[aria-sort="descending"] .sort::after { content: "\2193" / ""; opacity: 1; }
```

##### `Components/RangeSlider.razor`
Razor renders no input value, output text or fill style. The script owns them, so a re-render cannot fight it.
```razor
@using System.Globalization
@implements IAsyncDisposable
@inject IJSRuntime JsRuntime

<fieldset class="range" @ref="_root" data-unit="@Unit">
    <legend>@Label</legend>
    <output aria-live="off"></output>
    <div class="track">
        <span class="fill"></span>
        <input type="range" class="low" min="@Number(Min)" max="@Number(Max)" step="@Number(Step)" aria-label="@("Minimum " + Label.ToLowerInvariant())" />
        <input type="range" class="high" min="@Number(Min)" max="@Number(Max)" step="@Number(Step)" aria-label="@("Maximum " + Label.ToLowerInvariant())" />
    </div>
    <div class="ends"><span>@(Number(Min) + Unit)</span><span>@(Number(Max) + Unit + MaxSuffix)</span></div>
</fieldset>

@code {
    private ElementReference _root;
    private IJSObjectReference? _module;
    private IJSObjectReference? _slider;
    private DotNetObjectReference<RangeSlider>? _self;
    private (decimal? Low, decimal? High) _given;
    private (decimal? Low, decimal? High) _onScreen;
    private bool _mustPush;

    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;
    [Parameter, EditorRequired] public decimal Min { get; set; }
    [Parameter, EditorRequired] public decimal Max { get; set; }
    [Parameter] public decimal Step { get; set; } = 1;
    /// <summary>Text after each number, with any leading space.</summary>
    [Parameter] public string Unit { get; set; } = string.Empty;
    [Parameter] public string? MaxSuffix { get; set; }
    /// <summary>Null is no lower limit.</summary>
    [Parameter] public decimal? Low { get; set; }
    /// <summary>Null is no upper limit.</summary>
    [Parameter] public decimal? High { get; set; }
    [Parameter, EditorRequired] public EventCallback<(decimal? Low, decimal? High)> OnChanged { get; set; }

    // Pushes only when the page gives a value the handles do not show (Back, Clear filters), never because
    // a render arrives before the address has caught up with a drag.
    protected override void OnParametersSet()
    {
        if (_given == (Low, High))
        {
            return;
        }

        _given = (Low, High);
        _mustPush = _given != _onScreen;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _onScreen = _given;
            _mustPush = false;
            _module = await JsRuntime.InvokeAsync<IJSObjectReference>("import", "./Components/RangeSlider.razor.js");
            _self = DotNetObjectReference.Create(this);
            _slider = await _module.InvokeAsync<IJSObjectReference>("initialize", _root, _self, Low, High);
        }
        else if (_mustPush && _slider is not null)
        {
            _mustPush = false;
            _onScreen = _given;
            await _slider.InvokeVoidAsync("set", Low, High);
        }
    }

    [JSInvokable]
    public Task NotifyRangeChanged(decimal? low, decimal? high)
    {
        _onScreen = (low, high);
        return OnChanged.InvokeAsync(_onScreen);
    }

    private static string Number(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_slider is not null)
            {
                await _slider.InvokeVoidAsync("dispose");
                await _slider.DisposeAsync();
            }

            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
            // The circuit is gone, so there is nothing to clean up.
        }

        _self?.Dispose();
    }
}
```

##### `Components/RangeSlider.razor.js`
```js
export const NOTIFY_DELAY = 250;

export function initialize(root, dotNet, low, high) {
    const lower = root.querySelector('.low');
    const upper = root.querySelector('.high');
    const output = root.querySelector('output');
    const fill = root.querySelector('.fill');
    const unit = root.dataset.unit ?? '';
    const min = Number(lower.min);
    const max = Number(lower.max);
    const text = value => `${value}${unit}`;
    const percent = value => (Number(value) - min) / (max - min) * 100;
    const limits = () => [
        Number(lower.value) > min ? Number(lower.value) : null,
        Number(upper.value) < max ? Number(upper.value) : null,
    ];
    let timer;

    const draw = () => {
        const [from, to] = limits();
        if (from === null) {
            output.textContent = to === null ? 'Any' : `Up to ${text(to)}`;
        } else {
            output.textContent = to === null ? `${text(from)} or more` : `${text(from)} to ${text(to)}`;
        }

        fill.style.left = `${percent(lower.value)}%`;
        fill.style.right = `${100 - percent(upper.value)}%`;
        // When the handles meet high up, the lower one must be on top or neither can move.
        lower.style.zIndex = percent(lower.value) > 50 ? '2' : '';
        lower.setAttribute('aria-valuetext', from === null ? 'No minimum' : text(from));
        upper.setAttribute('aria-valuetext', to === null ? 'No maximum' : text(to));
    };

    const onInput = event => {
        if (Number(lower.value) > Number(upper.value)) {
            if (event.target === lower) {
                lower.value = upper.value;
            } else {
                upper.value = lower.value;
            }
        }

        draw();
    };

    // A held arrow key fires many changes; report the last.
    const onChange = () => {
        clearTimeout(timer);
        timer = setTimeout(() => dotNet.invokeMethodAsync('NotifyRangeChanged', ...limits()), NOTIFY_DELAY);
    };

    const set = (from, to) => {
        clearTimeout(timer);
        lower.value = String(from ?? min);
        upper.value = String(to ?? max);
        draw();
    };

    for (const input of [lower, upper]) {
        input.addEventListener('input', onInput);
        input.addEventListener('change', onChange);
    }

    set(low, high);

    return {
        set,
        dispose() {
            clearTimeout(timer);
            for (const input of [lower, upper]) {
                input.removeEventListener('input', onInput);
                input.removeEventListener('change', onChange);
            }
        },
    };
}
```

##### `Components/RangeSlider.razor.css`
```css
.range { border: 0; padding: 0; margin: 0; min-width: 0; }
.range legend { float: left; font: 700 0.9375rem var(--neba-font-display); }
.range output { float: right; font-size: 0.8125rem; font-weight: 600; color: var(--neba-blue-600, #1d4ed8); font-variant-numeric: tabular-nums; }
.track { clear: both; position: relative; height: 44px; }
.track::before, .fill { content: ""; position: absolute; top: 19px; height: 6px; border-radius: 3px; }
.track::before { left: 0; right: 0; background: var(--neba-gray-300, #d1d5db); }
.fill { background: var(--neba-blue-600, #1d4ed8); }
.track input { position: absolute; inset: 0; width: 100%; margin: 0; background: none; appearance: none; pointer-events: none; }
.track input::-webkit-slider-thumb { appearance: none; pointer-events: auto; width: 24px; height: 24px; border-radius: 50%; background: #fff; border: 3px solid var(--neba-blue-600, #1d4ed8); cursor: grab; }
.track input::-moz-range-thumb { pointer-events: auto; width: 18px; height: 18px; border-radius: 50%; background: #fff; border: 3px solid var(--neba-blue-600, #1d4ed8); cursor: grab; }
.track input:focus-visible { outline: none; }
.track input:focus-visible::-webkit-slider-thumb { outline: 3px solid var(--neba-blue-500, #3b82f6); outline-offset: 2px; }
.track input:focus-visible::-moz-range-thumb { outline: 3px solid var(--neba-blue-500, #3b82f6); outline-offset: 2px; }
.ends { display: flex; justify-content: space-between; font-size: 0.75rem; color: var(--neba-text-muted); }
@media (pointer: coarse) { .track input::-webkit-slider-thumb { width: 44px; height: 44px; } .track input::-moz-range-thumb { width: 38px; height: 38px; } }
:global(.dark) .track::before { background: var(--neba-gray-700, #374151); }
@media (forced-colors: active) { .track::before { background: CanvasText; } .fill { background: Highlight; } }
```
Blazor scoped CSS has no `:global`; write the dark rule as `.dark .track::before` (the compiler scopes only `.track`). Drop the `:global(...)` form above.

##### `Records/LaneStrip.razor`
```razor
<span class="lane" aria-hidden="true"><i style="width:@Width"></i></span>

@code {
    [Parameter, EditorRequired] public int Length { get; set; }

    private string Width => (Math.Min(Length, 60) * 100m / 60).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "%";
}
```

##### `Records/LaneStrip.razor.css`
```css
.lane { display: block; flex: 1; min-width: 90px; height: 14px; border-radius: 3px; background: var(--neba-gray-300, #d1d5db); overflow: hidden; }
.lane i { display: block; height: 100%; background: var(--neba-blue-600, #1d4ed8); }
@media (max-width: 767px) { .lane { display: none; } }
@media (forced-colors: active) { .lane { border: 1px solid CanvasText; } .lane i { background: Highlight; } }
```

#### Pages

##### `Records/OilPatternListQuery.cs`
```csharp
using System.Globalization;

using Neba.Api.Contracts.OilPatterns.ListOilPatterns;

namespace Neba.Website.Server.Management.Seasons.OilPatterns;

/// <summary>The list's state, as its address holds it. A null sort is by name.</summary>
internal sealed record OilPatternListQuery
{
    public const int LengthMin = 28, LengthMax = 58;
    public const decimal RatioMin = 0, RatioMax = 10, VolumeMin = 0, VolumeMax = 50;

    private static readonly string[] SortKeys = ["name", "length", "volume", "ratio", "category"];

    public string? Search { get; init; }
    public int? MinLength { get; init; }
    public int? MaxLength { get; init; }
    public decimal? MinRatio { get; init; }
    public decimal? MaxRatio { get; init; }
    public decimal? MinVolume { get; init; }
    public decimal? MaxVolume { get; init; }
    public string? Sort { get; init; }
    public bool Descending { get; init; }
    public int Page { get; init; } = 1;

    public bool HasFilters
        => Search is not null || MinLength is not null || MaxLength is not null || MinRatio is not null
            || MaxRatio is not null || MinVolume is not null || MaxVolume is not null;

    public static OilPatternListQuery Parse(
        string? search, string? minLength, string? maxLength, string? minRatio, string? maxRatio,
        string? minVolume, string? maxVolume, string? sort, string? desc, string? page)
    {
        var (lengthLow, lengthHigh) = Range(minLength, maxLength, LengthMin, LengthMax);
        var (ratioLow, ratioHigh) = Range(minRatio, maxRatio, RatioMin, RatioMax);
        var (volumeLow, volumeHigh) = Range(minVolume, maxVolume, VolumeMin, VolumeMax);
        var term = search?.Trim();

        return new()
        {
            Search = string.IsNullOrEmpty(term) ? null : term[..Math.Min(term.Length, 63)],
            MinLength = (int?)lengthLow,
            MaxLength = (int?)lengthHigh,
            MinRatio = ratioLow,
            MaxRatio = ratioHigh,
            MinVolume = volumeLow,
            MaxVolume = volumeHigh,
            Sort = sort != "name" && SortKeys.Contains(sort) ? sort : null,
            Descending = desc == "true",
            Page = int.TryParse(page, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number > 1 ? number : 1,
        };
    }

    /// <summary>Every pattern the filters keep, in the chosen order. Paging is the page's job.</summary>
    public IReadOnlyList<OilPatternSummaryResponse> Apply(IEnumerable<OilPatternSummaryResponse> patterns)
    {
        var kept = patterns.Where(Matches);

        var ordered = Sort switch
        {
            "length" => Order(kept, pattern => pattern.Length),
            "volume" => Order(kept, pattern => pattern.Volume),
            "ratio" => Order(kept, HigherRatio),
            "category" => Order(kept, CategoryRank),
            _ => Descending
                ? kept.OrderByDescending(pattern => pattern.Name, StringComparer.OrdinalIgnoreCase)
                : kept.OrderBy(pattern => pattern.Name, StringComparer.OrdinalIgnoreCase),
        };

        return [.. ordered.ThenBy(pattern => pattern.Name, StringComparer.OrdinalIgnoreCase).ThenBy(pattern => pattern.OilPatternId)];
    }

    private bool Matches(OilPatternSummaryResponse pattern)
        => (Search is null || pattern.Name.Contains(Search, StringComparison.OrdinalIgnoreCase))
            && (MinLength is null || pattern.Length >= MinLength)
            && (MaxLength is null || pattern.Length <= MaxLength)
            && (MinRatio is null || HigherRatio(pattern) >= MinRatio)
            && (MaxRatio is null || HigherRatio(pattern) <= MaxRatio)
            && (MinVolume is null || pattern.Volume >= MinVolume)
            && (MaxVolume is null || pattern.Volume <= MaxVolume);

    private IOrderedEnumerable<OilPatternSummaryResponse> Order<TKey>(
        IEnumerable<OilPatternSummaryResponse> patterns, Func<OilPatternSummaryResponse, TKey> key)
        => Descending ? patterns.OrderByDescending(key) : patterns.OrderBy(key);

    private static decimal HigherRatio(OilPatternSummaryResponse pattern) => Math.Max(pattern.LeftRatio, pattern.RightRatio);

    // Length category, then ratio category, from the names the API computed.
    private static int CategoryRank(OilPatternSummaryResponse pattern)
        => (pattern.LengthCategory switch { "Short" => 1, "Medium" => 2, _ => 3 }) * 10
            + pattern.RatioCategory switch { "Sport" => 1, "Challenge" => 2, _ => 3 };

    public OilPatternListQuery SortedBy(string key)
        => this with
        {
            Sort = key == "name" ? null : key,
            Descending = (Sort ?? "name") == key && !Descending,
            Page = 1,
        };

    public string ToHref()
    {
        List<string> parts = [];
        Add("search", Search is null ? null : Uri.EscapeDataString(Search));
        Add("minLength", Text(MinLength));
        Add("maxLength", Text(MaxLength));
        Add("minRatio", Text(MinRatio));
        Add("maxRatio", Text(MaxRatio));
        Add("minVolume", Text(MinVolume));
        Add("maxVolume", Text(MaxVolume));
        Add("sort", Sort);
        Add("desc", Descending ? "true" : null);
        Add("page", Page > 1 ? Text(Page) : null);

        return parts.Count == 0 ? OilPatternsModule.Route : OilPatternsModule.Route + "?" + string.Join('&', parts);

        void Add(string name, string? value)
        {
            if (value is not null)
            {
                parts.Add(name + "=" + value);
            }
        }
    }

    private static string? Text(decimal? value) => value?.ToString("0.##", CultureInfo.InvariantCulture);

    private static (decimal? Low, decimal? High) Range(string? low, string? high, decimal min, decimal max)
    {
        var from = Read(low, min, max);
        var to = Read(high, min, max);

        if (from > to)
        {
            return (null, null);
        }

        return (from == min ? null : from, to == max ? null : to);
    }

    private static decimal? Read(string? text, decimal min, decimal max)
        => decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            ? Math.Clamp(value, min, max)
            : null;
}
```

##### `Records/OilPatternList.razor`
As built, the draft below has one change. An address that a later request has replaced must not move the search box
or a slider back, so `OilPatternListAddresses` tracks the addresses asked for; the page takes an address as its state
only when it is the last one asked for or one it never asked for (Back). The sliders bind to `_target`, not `_query`.

```razor
@page "/management/oil-patterns"
@using System.Globalization
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.OilPatterns
@using Neba.Api.Contracts.OilPatterns.ListOilPatterns
@using Neba.Api.Contracts.Security
@using Neba.Website.Server.Management
@using Neba.Website.Server.Management.Seasons.OilPatterns
@using Neba.Website.Server.Services
@attribute [Authorize(Policy = OilPatternsModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))
@implements IDisposable

@inject ApiExecutor Executor
@inject IOilPatternsApi PatternsApi
@inject NavigationManager Navigation

<PageTitle>Oil Patterns - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Oil Patterns" Description="Every pattern NEBA has on file" HelpDocName="oil-patterns">
    <Actions>
        <AuthorizeView Policy="@Permissions.CreateOilPatterns.PolicyName">
            <Authorized>
                <a class="neba-btn neba-btn-primary" href="@OilPatternsModule.NewRoute">Add pattern</a>
            </Authorized>
        </AuthorizeView>
    </Actions>
</ManagementPageHeader>

<section class="mgmt-sheet mgmt-pad filters" aria-label="Filters">
    <RangeSlider Label="Distance" Unit=" ft" Min="@OilPatternListQuery.LengthMin" Max="@OilPatternListQuery.LengthMax"
                 Low="@_query.MinLength" High="@_query.MaxLength"
                 OnChanged="@(range => Apply(_target with { MinLength = (int?)range.Low, MaxLength = (int?)range.High, Page = 1 }))" />
    <RangeSlider Label="Ratio" Unit=":1" MaxSuffix=" +" Step="0.5m" Min="@OilPatternListQuery.RatioMin" Max="@OilPatternListQuery.RatioMax"
                 Low="@_query.MinRatio" High="@_query.MaxRatio"
                 OnChanged="@(range => Apply(_target with { MinRatio = range.Low, MaxRatio = range.High, Page = 1 }))" />
    <RangeSlider Label="Volume" Unit=" mL" Step="0.5m" Min="@OilPatternListQuery.VolumeMin" Max="@OilPatternListQuery.VolumeMax"
                 Low="@_query.MinVolume" High="@_query.MaxVolume"
                 OnChanged="@(range => Apply(_target with { MinVolume = range.Low, MaxVolume = range.High, Page = 1 }))" />
</section>

<div class="tools">
    <input type="search" class="neba-input search" aria-label="Search by name" placeholder="Search by name" autocomplete="off"
           maxlength="63" @bind="_term" @bind:event="oninput" @bind:after="DebounceAsync" />
    @if (_query.HasFilters)
    {
        <button type="button" class="neba-btn neba-btn-secondary" @onclick="Clear">Clear filters</button>
    }
    <span class="range-text mgmt-muted mgmt-small">@RangeText</span>
</div>

<DelayedSkeleton IsLoading="@_isLoading" Label="Loading oil patterns">
    <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
    <ChildContent>
        @if (_hasFailed)
        {
            <div class="mgmt-sheet empty" role="alert">
                <h2>Oil patterns could not be loaded</h2>
                <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadAsync">Try again</button>
            </div>
        }
        else if (_matches.Count == 0)
        {
            <div class="mgmt-sheet empty">
                <h2>No patterns match</h2>
                <p class="mgmt-muted">Widen a range or clear the filters.</p>
            </div>
        }
        else
        {
            <div class="mgmt-sheet scroll">
                <table class="neba-table neba-data-table patterns-table">
                    <thead>
                        <tr>
                            <SortableHeader Text="Name" IsActive="@IsSort("name")" Descending="@_query.Descending" OnSort="@(() => SortBy("name"))" />
                            <SortableHeader Text="Distance" IsActive="@IsSort("length")" Descending="@_query.Descending" OnSort="@(() => SortBy("length"))" />
                            <SortableHeader Text="Volume" IsActive="@IsSort("volume")" Descending="@_query.Descending" OnSort="@(() => SortBy("volume"))" />
                            <SortableHeader Text="Ratio L / R" IsActive="@IsSort("ratio")" Descending="@_query.Descending" OnSort="@(() => SortBy("ratio"))" />
                            <SortableHeader Text="Category" IsActive="@IsSort("category")" Descending="@_query.Descending" OnSort="@(() => SortBy("category"))" />
                            <th scope="col">Kegel</th>
                        </tr>
                    </thead>
                    <tbody>
                        @foreach (var pattern in _matches.Skip((_page - 1) * PageSize).Take(PageSize))
                        {
                            <tr @key="pattern.OilPatternId">
                                <td><a class="neba-link font-semibold" href="@OilPatternsModule.RecordHref(pattern.OilPatternId)">@pattern.Name</a></td>
                                <td><span class="lane-cell"><LaneStrip Length="@pattern.Length" /><b>@pattern.Length ft</b></span></td>
                                <td>@pattern.Volume.ToString("0.00#", CultureInfo.InvariantCulture) mL</td>
                                <td>@Ratio(pattern.LeftRatio) / @Ratio(pattern.RightRatio)</td>
                                <td>@pattern.LengthCategory, @pattern.RatioCategory</td>
                                <td>
                                    @if (pattern.KegelId is { } kegelId)
                                    {
                                        <a class="neba-link" href="@KegelPatternLink.For(kegelId)" target="_blank" rel="noopener noreferrer">View<span class="sr-only"> @pattern.Name in Kegel's library (opens in a new tab)</span></a>
                                    }
                                </td>
                            </tr>
                        }
                    </tbody>
                </table>
            </div>
        }
    </ChildContent>
</DelayedSkeleton>

<div class="pager">
    <ManagementPager PageNumber="@_page" PageSize="PageSize" TotalItems="@_matches.Count"
                     PageHref="@(page => (_query with { Page = page }).ToHref())" ShowPageNumber="true" AriaLabel="Oil pattern pages" />
</div>

@code {
    private const int PageSize = 25;

    private readonly CancellationTokenSource _leaving = new();
    private CancellationTokenSource? _debounce;
    private IReadOnlyCollection<OilPatternSummaryResponse> _patterns = [];
    private IReadOnlyList<OilPatternSummaryResponse> _matches = [];
    private int _page = 1;
    // _query is what the address says; _target is what was last asked for, which the address may not show yet.
    private OilPatternListQuery _query = new();
    private OilPatternListQuery _target = new();
    private string _term = string.Empty;
    private string? _sentSearch;
    private bool _isLoading = true;
    private bool _hasFailed;

    [SupplyParameterFromQuery(Name = "search")] public string? Search { get; set; }
    [SupplyParameterFromQuery(Name = "minLength")] public string? MinLength { get; set; }
    [SupplyParameterFromQuery(Name = "maxLength")] public string? MaxLength { get; set; }
    [SupplyParameterFromQuery(Name = "minRatio")] public string? MinRatio { get; set; }
    [SupplyParameterFromQuery(Name = "maxRatio")] public string? MaxRatio { get; set; }
    [SupplyParameterFromQuery(Name = "minVolume")] public string? MinVolume { get; set; }
    [SupplyParameterFromQuery(Name = "maxVolume")] public string? MaxVolume { get; set; }
    [SupplyParameterFromQuery(Name = "sort")] public string? Sort { get; set; }
    [SupplyParameterFromQuery(Name = "desc")] public string? Desc { get; set; }
    [SupplyParameterFromQuery(Name = "page")] public string? Page { get; set; }

    [Parameter] public int SearchDebounceMilliseconds { get; set; } = 300;

    private string RangeText
        => _isLoading || _hasFailed ? string.Empty : ManagementPager.RangeText(_page, PageSize, _matches.Count);

    protected override Task OnInitializedAsync() => LoadAsync();

    protected override void OnParametersSet()
    {
        // On the way to another page, this one still hears the new address.
        if (!IsAtThisPage())
        {
            return;
        }

        _query = _target = OilPatternListQuery.Parse(
            Search, MinLength, MaxLength, MinRatio, MaxRatio, MinVolume, MaxVolume, Sort, Desc, Page);

        if (_query.Search != _sentSearch)
        {
            _sentSearch = _query.Search;
            _term = _query.Search ?? string.Empty;
        }

        Show();
    }

    private void Show()
    {
        _matches = _query.Apply(_patterns);
        // A page past the end, from an old link or a narrower filter, shows the last page.
        _page = Math.Clamp(_query.Page, 1, Math.Max((_matches.Count + PageSize - 1) / PageSize, 1));
    }

    private bool IsAtThisPage()
        => string.Equals(Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, OilPatternsModule.Route, StringComparison.OrdinalIgnoreCase);

    private bool IsSort(string key) => (_query.Sort ?? "name") == key;

    private void SortBy(string key) => Apply(_target.SortedBy(key));

    private static string Ratio(decimal value) => value.ToString("0.0#", CultureInfo.InvariantCulture);

    private void Apply(OilPatternListQuery next)
    {
        if (next == _target || !IsAtThisPage())
        {
            return;
        }

        _target = next;
        _sentSearch = next.Search;
        Navigation.NavigateTo(next.ToHref(), replace: true);
    }

    private void Clear()
    {
        Cancel(ref _debounce);
        _term = string.Empty;
        Apply(new OilPatternListQuery { Sort = _target.Sort, Descending = _target.Descending });
    }

    private async Task DebounceAsync()
    {
        Cancel(ref _debounce);

        if (SearchDebounceMilliseconds > 0)
        {
            var debounce = _debounce = new CancellationTokenSource();

            try
            {
                await Task.Delay(SearchDebounceMilliseconds, debounce.Token);
            }
            catch (OperationCanceledException)
            {
                return; // A newer keystroke replaced this search.
            }
        }

        var term = _term.Trim();
        Apply(_target with { Search = term.Length == 0 ? null : term, Page = 1 });
    }

    private async Task LoadAsync()
    {
        _isLoading = true;
        _hasFailed = false;

        var result = await Executor.ExecuteAsync(
            "OilPatterns", "ListOilPatterns", PatternsApi.ListOilPatternsAsync, _leaving.Token);

        if (_leaving.IsCancellationRequested)
        {
            return;
        }

        _isLoading = false;
        _hasFailed = result.IsError;
        _patterns = result.IsError ? [] : result.Value.Items;
        Show();
    }

    private static void Cancel(ref CancellationTokenSource? source)
    {
        source?.Cancel();
        source?.Dispose();
        source = null;
    }

    public void Dispose()
    {
        _leaving.Cancel();
        _leaving.Dispose();
        Cancel(ref _debounce);
    }
}
```

##### `Records/OilPatternList.razor.css`
```css
.filters { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 2.125rem; }
.tools { display: flex; flex-wrap: wrap; gap: 0.75rem; align-items: center; margin: 0.875rem 0 0.625rem; }
.search { flex: 1 1 220px; max-width: 320px; }
.range-text { margin-left: auto; }
.scroll { overflow-x: auto; }
.patterns-table { font-size: 0.875rem; font-variant-numeric: tabular-nums; }
.lane-cell { display: flex; gap: 0.625rem; align-items: center; justify-content: flex-end; }
.lane-cell b { font-weight: 600; min-width: 2.75rem; text-align: right; }
.empty { display: grid; gap: 0.75rem; justify-items: center; padding: 2.75rem 1.125rem; text-align: center; }
.pager { margin-top: 0.75rem; }
@media (max-width: 900px) { .filters { grid-template-columns: minmax(0, 1fr); } }
/* The first column is the name here, not a short number. */
@media (max-width: 767px) {
    .patterns-table { --neba-data-table-first-col: minmax(0, 2.4fr); --neba-data-table-detail-left: 1 / 3; --neba-data-table-detail-inset: 1rem; }
}
```

##### `Records/CreateOilPattern.razor`
```razor
@page "/management/oil-patterns/new"
@using ErrorOr
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.OilPatterns
@using Neba.Api.Contracts.OilPatterns.CreateOilPattern
@using Neba.Website.Server.Management
@using Neba.Website.Server.Management.Seasons.OilPatterns
@using Neba.Website.Server.Services
@* As built: the portal lock replaces a page's policy with its module's View policy, so this page declares
   OilPatternsModule.Policy and wraps everything below in AuthorizeView on CreatePolicy, with NoAccessMessage. *@
@attribute [Authorize(Policy = OilPatternsModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))
@implements IDisposable

@inject ApiExecutor Executor
@inject IOilPatternsApi PatternsApi
@inject NavigationManager Navigation
@inject ToastService Toasts
@inject OilPatternWarningHandoff Handoff

<PageTitle>Add Oil Pattern - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Add oil pattern" Description="The Kegel ID is checked when you save." HelpDocName="oil-patterns" />

@if (_refusal is not null)
{
    <div class="mgmt-note mgmt-note-bad" role="alert"><span><strong>Not added.</strong> @_refusal</span></div>
}
@if (_isUnsure)
{
    <div class="mgmt-note mgmt-note-bad" role="alert">
        <span>The pattern may or may not have been added. <a class="neba-link" href="@OilPatternsModule.Route">Check the list</a> before adding it again.</span>
    </div>
}

<EditForm EditContext="_editContext" OnValidSubmit="AddAsync" class="mgmt-sheet mgmt-pad" style="max-width:720px">
    <DataAnnotationsValidator />
    <OilPatternFields Model="@_model" />
    <div class="flex flex-wrap gap-3 mt-4">
        <button type="submit" class="neba-btn neba-btn-primary" disabled="@_isSaving">@(_isSaving ? "Adding..." : "Add pattern")</button>
        <a class="neba-btn neba-btn-secondary" href="@OilPatternsModule.Route">Cancel</a>
    </div>
</EditForm>

<DirtyFormGuard IsDirty="@_isDirty" KeepsForm="@(_ => !_isDirty)" />

@code {
    private readonly OilPatternFormModel _model = new();
    private readonly EditContext _editContext;
    private bool _isDirty;
    private bool _isSaving;
    private bool _isUnsure;
    private bool _isDisposed;
    private string? _refusal;

    public CreateOilPattern()
    {
        _editContext = new EditContext(_model);
        _editContext.OnFieldChanged += MarkDirty;
    }

    // The fields are a child component, so a change there re-renders only them: the guard must hear of it from here.
    private void MarkDirty(object? sender, FieldChangedEventArgs args)
    {
        _isDirty = true;
        StateHasChanged();
    }

    private async Task AddAsync()
    {
        if (_isSaving)
        {
            return;
        }

        _isSaving = true;
        _isUnsure = false;
        _refusal = null;
        var request = new CreateOilPatternRequest { OilPattern = _model.ToInput() };

        var result = await Executor.ExecuteAsync(
            "OilPatterns", "CreateOilPattern", ct => PatternsApi.CreateOilPatternAsync(request, ct), CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _isSaving = false;

        if (result.IsError)
        {
            if (result.FirstError.Type is ErrorType.Validation or ErrorType.Conflict)
            {
                _refusal = result.FirstError.Description;
            }
            else
            {
                _isUnsure = true;
            }

            return;
        }

        _isDirty = false;
        Handoff.Hold(result.Value.OilPatternId, result.Value.Warnings);
        Toasts.Show("Pattern Added", result.Value.Name + " was added.", NotifySeverity.Success);
        Navigation.NavigateTo(OilPatternsModule.RecordHref(result.Value.OilPatternId));
    }

    public void Dispose()
    {
        _isDisposed = true;
        _editContext.OnFieldChanged -= MarkDirty;
    }
}
```

##### `Records/OilPatternRecord.razor`
```razor
@page "/management/oil-patterns/{OilPatternId}"
@using System.Globalization
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management
@using Neba.Website.Server.Management.Seasons.OilPatterns
@attribute [Authorize(Policy = OilPatternsModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>@(_record?.Name ?? "Oil Pattern") - BowlNEBA</PageTitle>

<p class="mgmt-small back"><a class="neba-link" href="@OilPatternsModule.Route">Back to Oil Patterns</a></p>

<ManagementPageHeader Title="@(_record?.Name ?? "Oil pattern")" HelpDocName="oil-patterns" />

<DelayedSkeleton IsLoading="@(_status == RecordStatus.Loading)" Label="Loading the oil pattern">
    <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Text" Rows="8" /></div></Skeleton>
    <ChildContent>
        @if (_status == RecordStatus.NotFound)
        {
            <p role="status">Oil pattern not found.</p>
        }
        else if (_status == RecordStatus.Failed)
        {
            <div class="mgmt-note mgmt-note-bad" role="alert">
                <span>This pattern could not be loaded.</span>
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadAsync">Try again</button>
            </div>
        }
        else if (_record is not null)
        {
            <p class="summary">
                <span class="mgmt-pill">@_record.LengthCategory</span>
                <span class="mgmt-pill">@_record.RatioCategory</span>
                @if (_record.KegelId is { } kegelId)
                {
                    <a class="neba-link" href="@KegelPatternLink.For(kegelId)" target="_blank" rel="noopener noreferrer">Open in Kegel's library<span class="sr-only"> (opens in a new tab)</span></a>
                }
            </p>

            <OilPatternKegelWarnings Warnings="@_warnings" />

            @if (_saveError is not null)
            {
                <div class="mgmt-note mgmt-note-bad" role="alert">
                    <span><strong>Not saved.</strong> @_saveError@(_offerReload ? " Your typing is still here." : null)</span>
                    @if (_offerReload)
                    {
                        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadAsync">Reload</button>
                    }
                </div>
            }
            @if (_deleteError is not null)
            {
                <div class="mgmt-note mgmt-note-bad" role="alert"><span><strong>Not deleted.</strong> @_deleteError</span></div>
            }

            <div class="layout">
                <section class="mgmt-sheet mgmt-pad" aria-label="Pattern">
                    @if (_canEdit)
                    {
                        <EditForm EditContext="_editContext" OnValidSubmit="SaveAsync">
                            <DataAnnotationsValidator />
                            <OilPatternFields Model="@_model" />
                            <button type="submit" class="neba-btn neba-btn-primary mt-4" disabled="@_isBusy">Save changes</button>
                        </EditForm>
                    }
                    else
                    {
                        <dl class="mgmt-facts">
                            <dt>Kegel ID</dt><dd>@_record.KegelId</dd>
                            <dt>Distance</dt><dd>@_record.Length ft</dd>
                            <dt>Volume</dt><dd>@_record.Volume.ToString("0.00#", CultureInfo.InvariantCulture) mL</dd>
                            <dt>Left ratio</dt><dd>@_record.LeftRatio.ToString("0.0#", CultureInfo.InvariantCulture)</dd>
                            <dt>Right ratio</dt><dd>@_record.RightRatio.ToString("0.0#", CultureInfo.InvariantCulture)</dd>
                        </dl>
                    }

                    <div class="lane-big">
                        <LaneStrip Length="@_record.Length" />
                        <div class="lane-ends"><span>Foul line</span><span>Oil ends at @_record.Length ft</span><span>60 ft</span></div>
                    </div>

                    @if (_canDelete)
                    {
                        <div class="delete">
                            <BlockableButton BlockedReason="@BlockedReason" ButtonClass="neba-btn-danger" IsBusy="@_isBusy"
                                             OnClick="@(() => _isConfirmingDelete = true)">Delete pattern</BlockableButton>
                        </div>
                    }
                </section>
                <section class="mgmt-sheet mgmt-pad" aria-labelledby="used-by">
                    <h2 id="used-by">Used by</h2>
                    @if (_record.Tournaments.Count == 0)
                    {
                        <p class="mgmt-muted">No tournament uses this pattern.</p>
                    }
                    else
                    {
                        <ul class="uses">
                            @foreach (var use in _record.Tournaments)
                            {
                                <li @key="use.TournamentId">
                                    <a class="neba-link" href="@("/tournaments/" + use.TournamentId)">@use.Name</a>
                                    <div class="mgmt-muted mgmt-small">@use.Season, @Dates(use.StartDate, use.EndDate)</div>
                                </li>
                            }
                        </ul>
                    }
                </section>
            </div>
        }
    </ChildContent>
</DelayedSkeleton>

<DirtyFormGuard IsDirty="@_isDirty" KeepsForm="@(_ => !_isDirty)" />

<ConfirmActionModal IsOpen="@_isConfirmingDelete" Title="Delete this pattern?"
                    Message="@((_record?.Name ?? "This pattern") + " will be removed from the library. This cannot be undone.")"
                    ConfirmLabel="Delete pattern" IsBusy="@_isBusy"
                    OnConfirm="DeleteAsync" OnCancel="@(() => _isConfirmingDelete = false)" />
```

##### `Records/OilPatternRecord.razor.cs`
```csharp
using System.Globalization;

using ErrorOr;

using Humanizer;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.GetOilPatternRecord;
using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;
using Neba.Api.Contracts.Security;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Tournaments;

namespace Neba.Website.Server.Management.Seasons.OilPatterns;

/// <summary>One oil pattern and the tournaments using it.</summary>
public sealed partial class OilPatternRecord : ComponentBase, IDisposable
{
    private enum RecordStatus { Loading, Loaded, NotFound, Failed }

    private CancellationTokenSource? _loadWork;
    private string? _loadedId;
    private OilPatternRecordResponse? _record;
    private OilPatternFormModel _model = new();
    private EditContext? _editContext;
    private IReadOnlyCollection<OilPatternKegelWarningResponse> _warnings = [];
    private RecordStatus _status;
    private string? _saveError;
    private string? _deleteError;
    private bool _offerReload;
    private bool _canEdit;
    private bool _canDelete;
    private bool _isDirty;
    private bool _isBusy;
    private bool _isConfirmingDelete;
    private bool _isDisposed;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IOilPatternsApi PatternsApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private OilPatternWarningHandoff Handoff { get; set; } = default!;
    [Inject] private AuthenticationStateProvider Authentication { get; set; } = default!;
    [Inject] private IAuthorizationService Authorization { get; set; } = default!;

    /// <summary>The pattern to show.</summary>
    [Parameter]
    public string OilPatternId { get; set; } = string.Empty;

    private string? BlockedReason
        => _record is { Tournaments.Count: > 0 }
            ? "Used by " + "tournament".ToQuantity(_record.Tournaments.Count)
            : null;

    private static string Dates(DateOnly start, DateOnly end)
    {
        var last = end.ToString("MMM d, yyyy", DisplayCulture.English);
        return start == end ? last : start.ToString("MMM d", DisplayCulture.English) + " to " + last;
    }

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        var user = (await Authentication.GetAuthenticationStateAsync()).User;
        _canEdit = (await Authorization.AuthorizeAsync(user, Permissions.EditOilPatterns.PolicyName)).Succeeded;
        _canDelete = (await Authorization.AuthorizeAsync(user, Permissions.DeleteOilPatterns.PolicyName)).Succeeded;
    }

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        // The next page's address reaches this one with no ID.
        if (OilPatternId.Length == 0 || _loadedId == OilPatternId)
        {
            return;
        }

        _warnings = Handoff.Take(OilPatternId);
        _isConfirmingDelete = false;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loadWork?.Cancel();
        _loadWork?.Dispose();
        _loadWork = new CancellationTokenSource();
        var token = _loadWork.Token;
        var id = _loadedId = OilPatternId;

        _status = RecordStatus.Loading;
        _record = null;
        _isDirty = false;
        _saveError = _deleteError = null;

        var result = await Executor.ExecuteAsync(
            "OilPatterns", "GetOilPatternRecord", ct => PatternsApi.GetOilPatternRecordAsync(id, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _status = result.FirstError.Type == ErrorType.NotFound ? RecordStatus.NotFound : RecordStatus.Failed;
            return;
        }

        _record = result.Value;
        _model = OilPatternFormModel.From(_record);
        Unsubscribe();
        _editContext = new EditContext(_model);
        _editContext.OnFieldChanged += MarkDirty;
        _status = RecordStatus.Loaded;
    }

    // The fields are a child component, so a change there re-renders only them: the guard must hear of it from here.
    private void MarkDirty(object? sender, FieldChangedEventArgs args)
    {
        _isDirty = true;
        StateHasChanged();
    }

    private void Unsubscribe()
    {
        if (_editContext is not null)
        {
            _editContext.OnFieldChanged -= MarkDirty;
        }
    }

    private async Task SaveAsync()
    {
        if (_isBusy || _record is not { } record)
        {
            return;
        }

        _isBusy = true;
        _saveError = _deleteError = null;
        _warnings = [];
        var request = new UpdateOilPatternRequest
        {
            OilPatternId = record.OilPatternId,
            Version = record.Version,
            OilPattern = _model.ToInput(),
        };

        // A save is not cancelled: leaving the page must not leave its outcome unknown.
        var result = await Executor.ExecuteAsync(
            "OilPatterns", "UpdateOilPattern",
            ct => PatternsApi.UpdateOilPatternAsync(record.OilPatternId, request, ct), CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _isBusy = false;

        if (!result.IsError)
        {
            _warnings = result.Value.Warnings;
            Toasts.Show("Pattern Saved", "The changes were saved.", NotifySeverity.Success);
            await LoadAsync();
            return;
        }

        switch (result.FirstError.Type)
        {
            case ErrorType.NotFound:
                _record = null;
                _isDirty = false;
                _status = RecordStatus.NotFound;
                break;
            case ErrorType.Validation:
                _saveError = result.FirstError.Description;
                _offerReload = false;
                break;
            case ErrorType.Conflict:
                _saveError = result.FirstError.Description;
                _offerReload = true;
                break;
            default:
                _saveError = "The save may or may not have gone through. Reload to check.";
                _offerReload = true;
                break;
        }
    }

    private async Task DeleteAsync()
    {
        if (_isBusy || _record is not { } record)
        {
            return;
        }

        _isBusy = true;
        _saveError = _deleteError = null;

        var result = await Executor.ExecuteAsync(
            "OilPatterns", "DeleteOilPattern",
            ct => PatternsApi.DeleteOilPatternAsync(record.OilPatternId, ct), CancellationToken.None);

        if (_isDisposed)
        {
            return;
        }

        _isBusy = false;
        _isConfirmingDelete = false;

        if (!result.IsError)
        {
            _isDirty = false;
            Toasts.Show("Pattern Deleted", record.Name + " was deleted.", NotifySeverity.Success);
            Navigation.NavigateTo(OilPatternsModule.Route);
            return;
        }

        _deleteError = result.FirstError.Description;

        if (result.FirstError.Type != ErrorType.Conflict)
        {
            return;
        }

        var fresh = await Executor.ExecuteAsync(
            "OilPatterns", "GetOilPatternRecord",
            ct => PatternsApi.GetOilPatternRecordAsync(record.OilPatternId, ct), CancellationToken.None);

        // Only the uses: taking the new version would let the typed input overwrite someone's change.
        if (!_isDisposed && !fresh.IsError && _record is not null)
        {
            _record = _record with { Tournaments = fresh.Value.Tournaments };
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        Unsubscribe();
        _loadWork?.Cancel();
        _loadWork?.Dispose();
    }
}
```
`System.Globalization` is used only by the `.razor` file; drop that `using` from the `.cs`.

##### `Records/OilPatternRecord.razor.css`
```css
.back { margin-bottom: 0.5rem; }
.summary { display: flex; flex-wrap: wrap; gap: 0.5rem; align-items: center; margin-bottom: 0.875rem; }
.layout { display: grid; grid-template-columns: minmax(0, 2fr) minmax(0, 1fr); gap: 1.125rem; align-items: start; }
.layout h2 { margin: 0; font: 700 1.0625rem/1.2 var(--neba-font-display); }
.lane-big { margin-top: 1.25rem; display: flex; flex-direction: column; gap: 0.25rem; }
.lane-ends { display: flex; justify-content: space-between; font-size: 0.75rem; color: var(--neba-text-muted); }
.delete { display: flex; justify-content: flex-end; margin-top: 1.125rem; }
.uses { list-style: none; padding: 0; margin: 0.75rem 0 0; display: grid; gap: 0.625rem; }
@media (max-width: 1000px) { .layout { grid-template-columns: minmax(0, 1fr); } }
/* In this column the strip's flex: 1 would give it no height. */
.lane-big ::deep .lane { flex: none; }
/* Unlike the list's, the big lane stays on phones. */
@media (max-width: 767px) { .lane-big ::deep .lane { display: block; } }
```

#### Lane Pattern page

##### `Tournaments/Portal/OilPatternPicker.razor`
Usings: replace the `CreateOilPattern` input namespace as Phase 1 moves it (add `Neba.Api.Contracts.OilPatterns`); drop `System.ComponentModel.DataAnnotations`. Add `@implements IDisposable`.

Switch and search:
```razor
@if (CanAdd)
{
    @* the existing neba-segmented-control div, unchanged *@
}
...
NoResultsText="@(CanAdd ? "No matching patterns — try \"Add new\" instead." : "No matching patterns.")"
...
@* after the chosen PatternCard *@
<OilPatternKegelWarnings Warnings="@_warnings" />
```
Replace the whole `else` block:
```razor
else
{
    <EditForm EditContext="_editContext" OnValidSubmit="AddNewPatternAsync" class="neba-space-y-4 p-4 rounded"
              style="border: 1px dashed var(--neba-gray-300); background: var(--neba-gray-050);">
        <DataAnnotationsValidator />
        <OilPatternFields Model="@_newPattern" IdPrefix="new-pattern" />
        @if (_createErrorMessage is not null)
        {
            <p class="text-sm text-red-600" role="alert">@_createErrorMessage</p>
        }
        <button type="submit" class="neba-btn neba-btn-secondary neba-btn-sm" disabled="@_isCreatingPattern">
            @(_isCreatingPattern ? "Adding…" : "Add to library")
        </button>
        <p class="text-sm text-[var(--neba-gray-500)]">This adds the pattern to NEBA's library right away. It is not set on this tournament until you save.</p>
    </EditForm>
}
```
Code changes. `GetValidationError` and `NewOilPatternModel` go; `_added`, `SetMode` and `SelectedPattern` stay. The `OilPatternSummaryResponse` added after a create uses `input.*` as below.
```csharp
[Parameter] public bool CanAdd { get; set; }

private OilPatternFormModel _newPattern = new();
private EditContext _editContext = default!;
private IReadOnlyCollection<OilPatternKegelWarningResponse> _warnings = [];

public bool HasUnaddedEntry => _mode == OilPatternMode.Create && _newPattern.HasEntry;

protected override void OnInitialized() => StartNewPattern();

private void StartNewPattern()
{
    Unsubscribe();
    _newPattern = new OilPatternFormModel();
    _editContext = new EditContext(_newPattern);
    _editContext.OnFieldChanged += HandleFieldChanged;
}

private void HandleFieldChanged(object? sender, FieldChangedEventArgs args) => _ = OnDirty.InvokeAsync();

private Task HandlePatternSelected(string? oilPatternId)
{
    _warnings = [];
    return SelectedIdChanged.InvokeAsync(oilPatternId);
}

private async Task AddNewPatternAsync()
{
    _createErrorMessage = null;
    _isCreatingPattern = true;
    var input = _newPattern.ToInput();

    var result = await OnCreatePatternRequestedAsync(new CreateOilPatternRequest { OilPattern = input }, CancellationToken.None);

    _isCreatingPattern = false;

    if (result.IsError)
    {
        _createErrorMessage = result.FirstError.Description;
        return;
    }

    _added.Add(new OilPatternSummaryResponse
    {
        OilPatternId = result.Value.OilPatternId,
        Name = result.Value.Name,
        Length = result.Value.Length,
        Volume = input.Volume,
        LeftRatio = input.LeftRatio,
        RightRatio = input.RightRatio,
        KegelId = input.KegelId,
        LengthCategory = result.Value.LengthCategory,
        RatioCategory = result.Value.RatioCategory,
    });

    _warnings = result.Value.Warnings;
    StartNewPattern();
    _lastFilterText = string.Empty;
    _mode = OilPatternMode.Pick;

    await SelectedIdChanged.InvokeAsync(result.Value.OilPatternId);
}

private void Unsubscribe()
{
    if (_editContext is not null)
    {
        _editContext.OnFieldChanged -= HandleFieldChanged;
    }
}

public void Dispose() => Unsubscribe();
```
In `SetMode`, the line that copies the search text into `_newPattern.Name` stays.

##### `Tournaments/Portal/LanePattern.razor`
```razor
@using Microsoft.AspNetCore.Components.Authorization
@using Neba.Api.Contracts.Security
@inject AuthenticationStateProvider Authentication
@inject IAuthorizationService Authorization
...
<OilPatternPicker ... CanAdd="@_canAddPattern" />
```
```csharp
private bool _canAddPattern;

// first lines of OnInitializedAsync
var user = (await Authentication.GetAuthenticationStateAsync()).User;
_canAddPattern = (await Authorization.AuthorizeAsync(user, Permissions.CreateOilPatterns.PolicyName)).Succeeded;
```

#### Tests (class and DisplayName)

**OilPatternsModuleTests**
- Oil Patterns should be in Seasons, above Tax Reporting, and own its pages
- Each page policy should match its permission

**OilPatternListQueryTests**
- A bad value should be dropped
- A value outside a slider should be clamped, and an end should mean no limit
- A minimum above its maximum should drop both
- An address should round-trip
- A new sort column should start ascending, and a second click should reverse it
- Each filter should include its edges, and ratio should use the higher side
- Each sort key should order both ways, ties by name

**OilPatternListTests**
- The patterns should load once, however the address changes
- The address should filter and sort what is shown
- A filter or sort change should return to page one and replace the history entry
- Typing should search once, after the pause
- A page past the end should show the last page
- Failed and empty lists should say so
- Add pattern should show only with Create
- A pattern with no Kegel ID should have a blank Kegel cell

**SortableHeaderTests**
- The header should say its sort state
- Clicking should raise the sort

**RangeSliderTests**
- The script should get the starting limits
- A reported change should reach the page
- New parameter values should be pushed to the script
- A render before the address catches up should push nothing

**CreateOilPatternTests**
- Missing required fields should send nothing
- A Kegel link should be sent as its ID
- Success should hold the warnings and open the pattern
- A refusal should keep the input and show the reason
- An unknown outcome should point to the list

**OilPatternRecordTests**
- The pattern, its uses and held warnings should show
- Someone who may only view should see facts and no buttons
- Save should send the loaded version
- A stale save should keep the input and offer Reload
- Delete should be blocked while the pattern is in use
- A confirmed delete should return to the list
- A delete refused as in use should refresh the uses and keep the version
- A missing pattern should say not found

**OilPatternFieldsTests**
- Each limit should be checked
- A bad Kegel ID should be refused

**OilPatternKegelWarningsTests**
- Each code should have its message

**OilPatternWarningHandoffTests**
- Warnings should be handed over once, to their own pattern only

**KegelPatternLinkTests**
- An ID or a library link should be read, and other text refused

**OilPatternPickerTests** (change: submit the form, set `CanAdd`)
- Without CanAdd there should be no Add new
- Warnings should show under the added pattern and clear on a new choice

**LanePatternTests**
- Add new should follow the Create permission

**ManagementModuleCatalogTests**: update the real module list. `ManagementSidebarTests` uses its own modules or single permissions; no change expected.

**Jest `Components/RangeSlider.razor.tests.js`**
- should stop the handles crossing
- should write each readout
- should report null at the ends
- should report once after a burst of changes
- should take new values and cancel a pending report
- should stop listening when disposed

**Playwright `tests/e2e/OilPatterns.spec.ts`**
- lists patterns and keeps search, filters and sort after a reload
- moves a slider by keyboard
- adds a pattern and shows the Kegel warning
- keeps the input when the add is refused
- edits, and keeps typing after a stale save
- blocks delete while used, and deletes an unused pattern
- asks before leaving unsaved changes
- hides actions without permission
- shows three sort headers on a phone

In `TournamentPortal.spec.ts`: quick-add warning; no Add new without Create.

#### Mock API (`tests/e2e/mock-api/mock-api-server.ts`)
- Add the four `OilPatterns.*` values to `ALL_PERMISSION_VALUES` and to Manager, Tournament Director and Webmaster; give Manager `Tournaments.SetLanePattern`.
- Give the existing `GET /oil-patterns` enough varied patterns to filter and page. Add `GET`, `PUT` and `DELETE /oil-patterns/{id}`, leaving exact `/oil-patterns` alone.
- `PUT` answers 409 on an old `version`; `DELETE` answers 409 when used.
- `POST` returns `warnings` (for a marker name such as "Mismatch") and stores the record.
- Key data by browser project for specs that change it. Failure tests use 4xx.

### Docs

- [x] `docs/help/oil-patterns.md` (new, one page for all three screens) with
  `tests/e2e/docs-screenshots/oil-patterns.spec.ts`.
- [x] `docs/help/management-portal.md` (Seasons section) and `lane-pattern.md` (Managers, Create permission, warnings).
- [x] `docs/policies/README.md`: four new rows and the changed `SetLanePattern` row.
- [x] `docs/architecture/management-portal.md`: record that adding a pattern lives in two places.

Help page outline, `docs/help/oil-patterns.md`: who may do what; the list (search, sliders, a handle at an end means no
limit, sorting, phone); add and the Kegel link; warnings and refusals; edit and a save over someone else's; delete and
why it is blocked. Screenshots: list, filtered list, add, warning, pattern page, blocked delete, confirm.
`lane-pattern.md`: Managers, the Create permission, "Distance", the Kegel messages, and retake `add-new.png`.

### Phase 2 notes

- The list shows "1-25 of N", as other portal lists do, not the mockup's "N of M patterns".
- The list calls the API once per visit. Changing a filter, sort or page calls nothing.
- The quick add's fields now sit in a form, so Enter adds. Field IDs do not change.
- A save sends the trimmed name.
- **Not checked, confirm while building:** colour variables such as `--neba-blue-600`, and that `.neba-input` is full
  width; that the warning holder survives the move from add to pattern page; overlaid range inputs in Safari and the
  44px thumbs; whether quick filter changes can deliver an older address after a newer one and overwrite the search box;
  passing an `ElementReference` from a child to JS; `::after` alternative text in older Safari.

## Commit plan

*(Confirmed 2026-12-22.)* `T` = `src/Neba.Api/Features/Tournaments`, `W` = `src/Neba.Website.Server`. Each commit holds its
own tests and factories, and the e2e mock change it needs.

1. **Plan the Oil Pattern Library**
   - This file and `docs/plans/mockups/oil-pattern-library/`.
   - So the work can be picked up from the repo alone.
2. **Add the oil pattern permissions and let Managers set lane patterns**
   - `Permission.cs`, `SecurityRoleSeeder.cs`, `PermissionsTests`, `SecurityRoleSeederTests`, the mock's permission
     lists, the permission lines in `docs/go-live/v1.6.0.md`.
   - Everything later is guarded by these.
3. **Limit oil pattern values and let a pattern be changed**
   - `T/Domain/OilPattern.cs` (without `Version`), `OilPatternErrors.cs`, `T/OilPatternInputValidator.cs`, the create
     validator, `OilPatternInput` moved up in Contracts with its `using` lines, the go-live query for out-of-limit rows.
   - Too-large values fail the save with a 500 today.
4. **Stop a delete from removing a tournament's pattern**
   - `Version`, `OilPatternConfiguration.cs`, the migration, the set-pattern handler's catch,
     `OilPatternConfigurationTests`, `TournamentOilPatternConfigurationTests`.
   - Also the audit classification snapshot, which gains the `xmin` row.
   - The foreign key cascades today.
5. **Check Kegel IDs against Kegel's library**
   - `src/Neba.Api/Kegel/`, `InfrastructureConfiguration.cs`, appsettings, `KegelPatternLibraryTests`, `KegelConfigurationTests`.
   - Lands alone, so the retry rules can be reviewed before anything calls it.
6. **Check the Kegel ID when a pattern is added**
   - `T/CreateOilPattern/`, `T/KegelCheckResultMapping.cs`, the warning contracts, `CreatedOilPatternResponse`, the
     website's retry setting, the mock's `POST /oil-patterns`.
   - Adds now return 201 with warnings and check `OilPatterns.Create`.
   - `GetOilPatternRecord` does not exist yet, so this commit sets `Location` by hand. Commit 7 changes it to
     `CreatedAtAsync`.
7. **Add an endpoint to read one oil pattern**
   - `T/GetOilPatternRecord/`, its contracts and Refit method.
   - The pattern page needs the version and the tournaments.
8. **Add an endpoint to edit an oil pattern**
   - `T/UpdateOilPattern/`, its contracts and Refit method.
9. **Add an endpoint to delete an unused oil pattern**
   - `T/DeleteOilPattern/`, its Refit method.
10. **Share the oil pattern form with the Lane Pattern page**
    - `W/Tournaments/`: `OilPatternFormModel`, `OilPatternFields`, `OilPatternKegelWarnings`, `KegelPatternLink`,
      `PatternCard`, `Portal/OilPatternPicker`, `Portal/LanePattern`; `OilPatternPickerTests`, `LanePatternTests`,
      `TournamentPortal.spec.ts`.
    - One form before a second place uses it.
11. **Add a two-handle slider and a sortable table header**
    - `W/Components/`: `RangeSlider`, `SortableHeader`, their bUnit and Jest tests.
    - Reviewable without the page that uses them. Try the slider in Safari here.
12. **Add the Oil Patterns list under Seasons**
    - `ManagementGroups`, `ManagementModuleCatalog`, `OilPatternsModule`, `OilPatternList`, `OilPatternListQuery`,
      `LaneStrip`, their tests, `OilPatterns.spec.ts` (list), mock patterns.
    - Its links to the pattern and add pages work after the next two commits.
13. **Add the oil pattern page**
    - `OilPatternRecord`, `OilPatternWarningHandoff` and its registration in `Program.cs`, tests, the mock's
      `GET`, `PUT` and `DELETE /oil-patterns/{id}`, `OilPatterns.spec.ts` (edit, delete).
    - Before the add page, which opens it.
14. **Add the page for adding an oil pattern**
    - `CreateOilPattern`, tests, `OilPatterns.spec.ts` (add, warnings).
15. **Document the Oil Pattern Library**
    - `docs/help/` (new `oil-patterns.md`, `management-portal.md`, `lane-pattern.md`) with screenshots,
      `docs/policies/README.md`, `docs/architecture/management-portal.md`, `docs/ubiquitous-language.md`.

Commit messages end with the session's attribution lines. The PR's base is `release/v1.6.0`.
