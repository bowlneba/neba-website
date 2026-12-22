# Tournament Portal: lane pattern (#307)

Staff choose a tournament's lane pattern, and when bowlers may see it, on a Lane Pattern page in the Tournament Portal. The
create and edit pages stop offering it. This is the portal's first real area. It does not manage the pattern library (#325).

## Implementing this plan

This file is about 1,400 lines. **Do not read it all.** Read, in this order:

1. This section.
2. "Decisions locked in during scoping", with its UI flow.
3. "Commit plan".
4. Only the sections the current commit needs (map below).

**When two parts disagree:** decisions, then the commit plan, then the code drafts, then #307 and the docs. Where the
repo's names differ from the plan's, the repo wins: fix the plan when you find one.

**State of the drafts.** Planning only: nothing has been compiled or tested. Names were checked against the repo on
2026-12-22. Not checked: that the new help doc needs no registration, and that analyzers accept the drafts as written.
Removing the `TournamentInput` fields breaks both website pages until commit 8 changes them together.

**For each commit:**

1. Read its entry and its sections.
2. Make the changes in this session.
3. Run `dotnet build`, then the tests below. Show failures, not whole logs.
4. Fix failures. Update the plan if the code moved away from it.
5. Stage the files by name, commit with the entry's subject and the session's attribution lines, and tick the box.

| Commits | Tests |
| --- | --- |
| 2 | `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Security"` |
| 3, 4 | `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Tournaments"` (integration tests need Docker) |
| 5 | `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Tournaments"`; then, for the new required field, `dotnet test --project tests/Neba.Website.Tests` and `npm run test:e2e -- tests/e2e/TournamentDetail.spec.ts` |
| 6, 7 | `dotnet test --project tests/Neba.Website.Tests`; for 7 also `npm run test:e2e -- tests/e2e/TournamentPortal.spec.ts` |
| 8 | Both test projects in full (`Neba.Api.Tests` holds the architecture tests), then `npm run test:e2e` |

**Do not:**

- Spawn subagents.
- Add a migration or a feature flag.
- Change the public tournament page.
- Delete the other sample areas, or build the real portal overview.
- Add support for two patterns, or manage the pattern library (#325).
- Push or open a PR unless asked.

**Commit to section map**

| Commit | Sections |
| --- | --- |
| 1 | None |
| 2 | Phase 1: "Permission" |
| 3 | Phase 1: "Domain" (not the `Update` change), the domain row of "Tests" |
| 4 | Phase 1: "Set the pattern", "Remove the pattern" |
| 5 | Phase 1: "Reads" |
| 6 | Phase 2: "Areas and placeholders" (`IsPlaceholder` and the sidebar only) |
| 7 | Phase 2: "Shared pieces" (`PatternCard`), "Pattern picker", "Portal page", "Areas and placeholders" (the rest); "Mockups" |
| 8 | Phase 1: "Create and edit", "Pattern library add", the `Update` part of "Domain"; Phase 2: "Shared pieces" (`PatternCategoryFields`), "Create page", "Edit page"; "Mockups" |
| 9 | Phase 2: "Docs" |

**Added after review:** the overview has a real lane pattern row (`OverviewChecklist`, holders of Set Lane Pattern only),
and the Lane Pattern page names the saved pattern. This adds to "delete the other sample areas, or build the real portal
overview" in "Do not": one row only.

**Built in commit 7 beyond the drafts:** `PatternCard` also takes the two category names, which the mockup shows beside the
numbers, and the page shows "Patterns Not Loaded" when the library cannot be read. The "No pattern chosen yet" card stays
until a save, so it sits above a chosen, unsaved pattern.

**Mockups** are in `docs/plans/mockups/tournament-portal-lane-pattern/`. Both files are approved as they are.

**Progress**

- [x] 1. Plan the Tournament Portal's lane pattern page
- [x] 2. Add the Set Lane Pattern permission
- [x] 3. Let a tournament set and remove its oil pattern
- [x] 4. Add endpoints to set and remove a tournament's oil pattern
- [x] 5. Show an unrevealed pattern only to those who may set it
- [x] 6. Mark the portal's sample areas as placeholders
- [x] 7. Add the Tournament Portal's Lane Pattern page
- [x] 8. Stop offering the pattern on the create and edit pages
- [x] 9. Document who sets a lane pattern and where

## Decisions locked in during scoping

All dated 2026-12-22.

- **Not critical.** No money or personal data, so no separate NFR targets. The one thing to protect is an unrevealed pattern.
- **New permission** `Tournaments.SetLanePattern` ("Set Lane Pattern"), held by Admin, Webmaster and Tournament Director.
  It opens the portal area, guards the two new endpoints, and alone lets a person see a pattern before its reveal.
  Managers can edit tournaments but lose sight of an unrevealed pattern. They have it today.
- **One pattern per tournament.** Only the Masters had two. The database still records rounds, so a later ticket can add it.
- **The pattern can change at any time,** before or after the reveal and after the tournament starts. The Discord
  announcement is never posted twice.
- **No feature flag.**
- **The public tournament page does not change** in layout or wording. Only who may see an unrevealed pattern changes.
- **Categories.** The saved length and ratio categories are the plan for the season (#324 sets them). Once a pattern is
  set, revealed or not, every page shows the pattern's categories instead. In practice the length matches.
- **Edit details** shows a set pattern read only, with a button to the portal. *Supersedes* #307's "create and edit pages
  no longer offer them" only in that the edit page still shows the pattern.
- **Sample areas stay, marked.** Only the Lane Pattern sample goes, along with its row on the overview's sample list. The
  other sample areas get an asterisk in the sidebar. *Supersedes* #307's "removes the five sample areas and the sample
  notice" and "builds the real overview".
- **#325 is not blocked by #307.** Its ticket now lists, as a point to discuss, where patterns are added from. Until then
  the portal page keeps "Add new".
- **Defaults taken (correct any):**
  - The sidebar group names stay as they are.
  - The portal's help button arrives with the Lane Pattern page.
  - Adding a pattern to the library (`POST /oil-patterns`) moves from `CreateTournament` to `Tournaments.SetLanePattern`.
  - Removing a pattern also clears the reveal time.
  - Two people saving at once: the last save wins. No concurrency token.
  - A tournament with two patterns shows its saved categories, and saving a pattern in the portal leaves only that one.
    Such rows can only come from today's edit page, which adds a second pattern when the pattern is changed. The saved
    categories are then the latest choice's.
- **The Masters history holds one pattern each.** If NEBA hosts it again, a new ticket adds UI support for two patterns
  and backfills the past ones.
  - **Remove pattern** asks to confirm first.
  - For a tournament that already has two patterns, Edit details still says the categories come from the pattern. Left
    as is, since go-live fixes those rows.
- **Still open:** which ticket builds the real portal overview. It does not block this work.
- **If the product owner answers anything further,** write it into #307 too.

### UI flow

1. **Edit details** shows the categories and whether a pattern is set. A person who may set it gets a button to the
   portal.
2. **Portal, Lane Pattern:** pick or add a pattern, set when bowlers see it, save. Or remove it.
3. **Create** asks for the categories only.

## Phase 1: API

Paths are under `src/Neba.Api/Features/Tournaments/` unless they start with `src/`. New handlers and endpoints register by
scanning, so there is no DI change. No migration.

### Permission

`src/Neba.Api.Contracts/Security/Permission.cs`, in the Tournaments region. Do **not** add it to
`TournamentManagementPermissions`.

```csharp
/// <summary>
/// Permission to set or remove a tournament's lane pattern, and to see it before its reveal.
/// </summary>
public static readonly Permissions SetLanePattern = new("Tournaments.SetLanePattern", "Set Lane Pattern");
```

`src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs`: add `Permissions.SetLanePattern,` after
`Permissions.ManageTournamentStatus,` in the `Webmaster` and `TournamentDirector` lists.

### Domain

`Domain/Tournament.cs`, next to `AddOilPattern` (which stays):

```csharp
/// <summary>
/// Leaves <paramref name="oilPatternId"/> as the tournament's only oil pattern and sets its reveal time.
/// </summary>
public ErrorOr<Updated> SetOilPattern(OilPatternId oilPatternId, DateTimeOffset? revealDateTime)
{
    _oilPatterns.RemoveAll(pattern => pattern.OilPatternId != oilPatternId);

    if (_oilPatterns.Count == 0)
    {
        var added = AddOilPattern(oilPatternId, TournamentRound.Qualifying, TournamentRound.MatchPlay);

        if (added.IsError)
        {
            return added.Errors;
        }
    }

    OilPatternRevealDateTime = TruncateToMicroseconds(revealDateTime);

    return Result.Updated;
}

/// <summary>
/// Removes the oil pattern and its reveal time. Does nothing when there is neither.
/// </summary>
public void RemoveOilPattern()
{
    _oilPatterns.Clear();
    OilPatternRevealDateTime = null;
}
```

`Update`: delete the `oilPatternRevealDateTime` parameter and its assignment, and replace the two category assignments.
The caller must load `OilPatterns`.

```csharp
// With a pattern set, every page shows the pattern's categories, and the saved ones are the season's plan.
// Keep the plan.
if (_oilPatterns.Count != 1)
{
    PatternLengthCategory = patternLengthCategory;
    PatternRatioCategory = patternRatioCategory;
}
```

`Create` keeps its `oilPatternRevealDateTime` parameter: factories and tests use it.

`Domain/TournamentPatternCategories.cs` (new):

```csharp
namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// The length and ratio categories a tournament shows: the oil pattern's when it has exactly one, otherwise
/// the saved ones. A tournament with two patterns has no single answer, so it shows the saved ones.
/// </summary>
internal static class TournamentPatternCategories
{
    public static (string? Length, string? Ratio) Resolve(
        string? savedLength,
        string? savedRatio,
        IReadOnlyCollection<(int Length, decimal LeftRatio, decimal RightRatio)> patterns)
    {
        if (patterns.Count != 1)
        {
            return (savedLength, savedRatio);
        }

        var (length, leftRatio, rightRatio) = patterns.Single();

        return (
            PatternLengthCategory.FromLength(length).Name,
            PatternRatioCategory.FromRatio(Math.Max(leftRatio, rightRatio)).Name);
    }
}
```

### Set the pattern (`SetTournamentOilPattern/`)

`src/Neba.Api.Contracts/Tournaments/SetTournamentOilPattern/`:

```csharp
namespace Neba.Api.Contracts.Tournaments.SetTournamentOilPattern;

/// <summary>
/// The pattern a tournament uses and when bowlers may see it.
/// </summary>
public sealed record SetTournamentOilPatternInput
{
    /// <summary>The ULID of a pattern in the library.</summary>
    /// <example>01JX0000000000000000000040</example>
    public required string OilPatternId { get; init; }

    /// <summary>When bowlers may see the pattern; null shows it at once.</summary>
    /// <example>2027-01-15T23:00:00+00:00</example>
    public DateTimeOffset? RevealDateTime { get; init; }
}

/// <summary>
/// Sets a tournament's oil pattern, replacing any it has.
/// </summary>
public sealed record SetTournamentOilPatternRequest
{
    /// <summary>The ULID string identifying the tournament.</summary>
    /// <example>01JX0000000000000000000001</example>
    public required string Id { get; init; }

    /// <summary>The pattern and its reveal time.</summary>
    public required SetTournamentOilPatternInput Pattern { get; init; }
}
```

(One type per file.)

`ITournamentsApi.cs`:

```csharp
/// <summary>
/// Sets a tournament's oil pattern, replacing any it has.
/// </summary>
[Put("/tournaments/{id}/oil-pattern")]
Task<IApiResponse> SetTournamentOilPatternAsync(string id, SetTournamentOilPatternRequest request, CancellationToken cancellationToken = default);

/// <summary>
/// Removes a tournament's oil pattern and its reveal time.
/// </summary>
[Delete("/tournaments/{id}/oil-pattern")]
Task<IApiResponse> RemoveTournamentOilPatternAsync(string id, CancellationToken cancellationToken = default);
```

`SetTournamentOilPatternCommand.cs`:

```csharp
internal sealed record SetTournamentOilPatternCommand
    : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }

    public required OilPatternId OilPatternId { get; init; }

    public DateTimeOffset? RevealDateTime { get; init; }
}
```

`SetTournamentOilPatternCommandHandler.cs`:

```csharp
internal sealed class SetTournamentOilPatternCommandHandler(
    AppDbContext appDbContext,
    IFusionCache cache,
    IBackgroundJobScheduler backgroundJobScheduler,
    TimeProvider timeProvider,
    IOptions<OilPatternAnnouncementSettings> announcementSettings)
    : ICommandHandler<SetTournamentOilPatternCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(SetTournamentOilPatternCommand command, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .Include(t => t.OilPatterns)
            .SingleOrDefaultAsync(t => t.Id == command.TournamentId, cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(command.TournamentId);
        }

        if (!await appDbContext.OilPatterns.AnyAsync(p => p.Id == command.OilPatternId, cancellationToken))
        {
            return TournamentErrors.OilPatternNotFound(command.OilPatternId);
        }

        var previousRevealDateTime = tournament.OilPatternRevealDateTime;

        var result = tournament.SetOilPattern(command.OilPatternId, command.RevealDateTime);

        if (result.IsError)
        {
            return result.Errors;
        }

        await appDbContext.SaveChangesAsync(cancellationToken);

        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.Id}", token: cancellationToken);
        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.SeasonId}", token: cancellationToken);

        var now = timeProvider.GetUtcNow();

        if (tournament.OilPatternRevealDateTime is { } revealAt && revealAt > now)
        {
            backgroundJobScheduler.Schedule(
                new EvictOilPatternRevealCacheJob { TournamentId = tournament.Id, SeasonId = tournament.SeasonId },
                revealAt);
        }

        backgroundJobScheduler.ScheduleOilPatternAnnouncement(
            tournament, now, announcementSettings.Value.Delay, previousRevealDateTime);

        return Result.Updated;
    }
}
```

`SetTournamentOilPatternEndpoint.cs`:

```csharp
internal sealed class SetTournamentOilPatternEndpoint(Messaging.ICommandHandler<SetTournamentOilPatternCommand, Updated> commandHandler)
    : Endpoint<SetTournamentOilPatternRequest>
{
    private readonly Messaging.ICommandHandler<SetTournamentOilPatternCommand, Updated> _commandHandler = commandHandler;

    public override void Configure()
    {
        Put("{id}/oil-pattern");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.SetLanePattern.PolicyName);

        Description(description => description
            .WithName("SetTournamentOilPattern")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(SetTournamentOilPatternRequest req, CancellationToken ct)
    {
        var command = new SetTournamentOilPatternCommand
        {
            TournamentId = new TournamentId(req.Id),
            OilPatternId = new OilPatternId(req.Pattern.OilPatternId),
            RevealDateTime = req.Pattern.RevealDateTime
        };

        var result = await _commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                await Send.NotFoundAsync(ct);
                // Stryker disable once Statement
                return;
            }

            await TournamentMutationResultSender.SendConflictOrValidationErrorsAsync(
                result.FirstError, result.Errors, error => AddError(error), Send.ErrorsAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
```

`SetTournamentOilPatternRequestValidator.cs`:

```csharp
internal sealed class SetTournamentOilPatternRequestValidator
    : Validator<SetTournamentOilPatternRequest>
{
    public SetTournamentOilPatternRequestValidator()
    {
        RuleFor(r => r.Id)
            .NotEmpty().WithErrorCode("SetTournamentOilPatternRequest.IdRequired").WithMessage("Tournament ID is required.")
            .Length(26).WithErrorCode("SetTournamentOilPatternRequest.IdInvalidLength").WithMessage("Tournament ID must be a 26-character ULID.");

        RuleFor(r => r.Pattern)
            .NotNull().WithErrorCode("SetTournamentOilPatternRequest.PatternRequired").WithMessage("Pattern is required.");

        RuleFor(r => r.Pattern.OilPatternId)
            .NotEmpty().WithErrorCode("SetTournamentOilPatternRequest.OilPatternIdRequired").WithMessage("Oil pattern ID is required.")
            .Length(26).WithErrorCode("SetTournamentOilPatternRequest.OilPatternIdInvalidLength").WithMessage("Oil pattern ID must be a 26-character ULID.")
            .When(r => r.Pattern is not null);
    }
}
```

`SetTournamentOilPatternSummary.cs`:

```csharp
internal sealed class SetTournamentOilPatternSummary : Summary<SetTournamentOilPatternEndpoint>
{
    public SetTournamentOilPatternSummary()
    {
        Summary = "Sets a tournament's oil pattern.";
        Description = "Replaces the tournament's oil pattern and sets when bowlers may see it. Allowed whatever the " +
                      "tournament's status. Requires the Tournaments.SetLanePattern permission.";

        ExampleRequest = new SetTournamentOilPatternRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIK",
            Pattern = new SetTournamentOilPatternInput
            {
                OilPatternId = "01JSTX1234567890ABCDEFGHIM",
                RevealDateTime = new DateTimeOffset(2027, 1, 15, 23, 0, 0, TimeSpan.Zero),
            },
        };

        Response(204, "Oil pattern set.");
        Response(400, "Tournament ID or oil pattern ID failed structural validation.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.SetLanePattern permission.");
        Response(404, "Tournament was not found.");
        Response(409, "The specified oil pattern was not found.");
    }
}
```

### Remove the pattern (`RemoveTournamentOilPattern/`)

```csharp
internal sealed record RemoveTournamentOilPatternCommand
    : ICommand<Deleted>
{
    public required TournamentId TournamentId { get; init; }
}

internal sealed class RemoveTournamentOilPatternCommandHandler(AppDbContext appDbContext, IFusionCache cache)
    : ICommandHandler<RemoveTournamentOilPatternCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(RemoveTournamentOilPatternCommand command, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .Include(t => t.OilPatterns)
            .SingleOrDefaultAsync(t => t.Id == command.TournamentId, cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(command.TournamentId);
        }

        // Saving an unchanged tournament writes nothing, so a repeat call needs no branch of its own.
        tournament.RemoveOilPattern();

        await appDbContext.SaveChangesAsync(cancellationToken);

        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.Id}", token: cancellationToken);
        await cache.RemoveByTagAsync($"neba:tournaments:{tournament.SeasonId}", token: cancellationToken);

        return Result.Deleted;
    }
}

internal sealed class RemoveTournamentOilPatternRequest
{
    public required string Id { get; set; }
}

internal sealed class RemoveTournamentOilPatternRequestValidator
    : Validator<RemoveTournamentOilPatternRequest>
{
    public RemoveTournamentOilPatternRequestValidator()
    {
        RuleFor(r => r.Id)
            .NotEmpty().WithErrorCode("RemoveTournamentOilPatternRequest.IdRequired").WithMessage("Id is required.")
            .Length(26).WithErrorCode("RemoveTournamentOilPatternRequest.IdInvalidLength").WithMessage("Id must be a 26-character ULID.");
    }
}

internal sealed class RemoveTournamentOilPatternEndpoint(Messaging.ICommandHandler<RemoveTournamentOilPatternCommand, Deleted> commandHandler)
    : Endpoint<RemoveTournamentOilPatternRequest>
{
    private readonly Messaging.ICommandHandler<RemoveTournamentOilPatternCommand, Deleted> _commandHandler = commandHandler;

    public override void Configure()
    {
        Delete("{id}/oil-pattern");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.SetLanePattern.PolicyName);

        Description(description => description
            .WithName("RemoveTournamentOilPattern")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(RemoveTournamentOilPatternRequest req, CancellationToken ct)
    {
        var command = new RemoveTournamentOilPatternCommand { TournamentId = new TournamentId(req.Id) };
        var result = await _commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}

internal sealed class RemoveTournamentOilPatternSummary : Summary<RemoveTournamentOilPatternEndpoint>
{
    public RemoveTournamentOilPatternSummary()
    {
        Summary = "Removes a tournament's oil pattern.";
        Description = "Removes the oil pattern and its reveal time. Succeeds when the tournament has none. Requires " +
                      "the Tournaments.SetLanePattern permission.";

        Response(204, "The tournament has no oil pattern.");
        Response(400, "Tournament ID failed structural validation.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.SetLanePattern permission.");
        Response(404, "Tournament was not found.");
    }
}
```

### Create and edit

`TournamentInput` (contracts): delete `OilPatternId` and `OilPatternRevealDateTime`. Reword the two category summaries:
"Pattern length (ratio) category name. Ignored on edit while the tournament has an oil pattern."

`TournamentInputValidator`: delete the last rule (`OilPatternAndManualCategoriesConflict`).

`TournamentInputMapper`: delete `ToOilPatternId`.

`CreateTournamentCommand`, `EditTournamentCommand`: delete `OilPatternId` and `OilPatternRevealDateTime`. Delete the two
matching lines in each endpoint's mapping (and `OilPatternId` / reveal values in each summary's example).

`TournamentSeasonAndPatternResolver.cs` becomes `TournamentSeasonResolver.cs`:

```csharp
/// <summary>
/// Resolves the season a tournament's dates fall in and confirms an optional bowling center exists. Shared by
/// the create and edit command handlers.
/// </summary>
internal static class TournamentSeasonResolver
{
    public static async Task<ErrorOr<Season>> ResolveAsync(
        AppDbContext appDbContext,
        DateOnly startDate,
        DateOnly endDate,
        CertificationNumber? bowlingCenterId,
        CancellationToken cancellationToken)
    {
        var season = await appDbContext.Seasons
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.StartDate <= startDate && s.EndDate >= endDate, cancellationToken);

        if (season is null)
        {
            return TournamentErrors.NoSeasonForDates(startDate, endDate);
        }

        if (bowlingCenterId is { } certificationNumber
            && !await appDbContext.BowlingCenters.AnyAsync(bc => bc.CertificationNumber == certificationNumber, cancellationToken))
        {
            return TournamentErrors.BowlingCenterNotFound(certificationNumber);
        }

        return season;
    }
}
```

`CreateTournamentCommandHandler`: pass `command.PatternLengthCategory` / `PatternRatioCategory` straight to
`Tournament.Create`; drop `oilPatternRevealDateTime:`, the `AddOilPattern` block and both job calls. Its
`IBackgroundJobScheduler`, `TimeProvider` and `IOptions<OilPatternAnnouncementSettings>` dependencies go.

`EditTournamentCommandHandler`: keep `.Include(t => t.OilPatterns)`; pass the command's categories to `Update`; drop the
reveal argument, the `AddOilPattern` block, `previousRevealDateTime`, the announcement call and the settings dependency.
**Keep** the `EvictOilPatternRevealCacheJob` scheduling: the job carries the season ID, and an edit can move the
tournament to another season.

### Reads

`Domain/OilPatternRevealPolicy.cs`:

```csharp
public static bool IsRevealed(DateTimeOffset? revealDateTime, bool callerMaySetLanePattern, DateTimeOffset now) =>
    callerMaySetLanePattern || revealDateTime is null || revealDateTime <= now;
```

(Update its XML comment to name the Set Lane Pattern permission.)

`GetTournamentQuery`, `ListTournamentsInSeasonQuery`, `ListUpcomingTournamentsQuery`: add

```csharp
public required bool CallerMaySetLanePattern { get; init; }
```

The three endpoints set it, and `ListUpcomingTournamentsQueryHandler` passes it to the season query:

```csharp
CallerMaySetLanePattern = User.HasAnyPermission([PermissionCatalog.SetLanePattern])
```

`src/Neba.Api/Caching/CacheDescriptors.cs`: `ListForSeason` and `TournamentDetail` take `bool callerMaySetLanePattern`
(document it as a `<param>`) and pass it to:

```csharp
private static string ResolveScope(bool callerIsAuthenticated, bool callerHasTournamentManagementPermission, bool callerMaySetLanePattern)
{
    var scope = callerIsAuthenticated ? AuthenticatedScope : PublicScope;

    if (callerHasTournamentManagementPermission)
    {
        scope = ManagementScope;
    }

    // Without this, a person who may not see an unrevealed pattern could be served the copy cached for one who may.
    return callerMaySetLanePattern ? $"{scope}+lane-pattern" : scope;
}
```

`GetTournamentQueryHandler`:

```csharp
var revealed = OilPatternRevealPolicy.IsRevealed(
    row.OilPatternRevealDateTime, query.CallerMaySetLanePattern, timeProvider.GetUtcNow());

var (lengthCategory, ratioCategory) = TournamentPatternCategories.Resolve(
    row.PatternLengthCategory,
    row.PatternRatioCategory,
    [.. row.OilPatterns.Select(p => (p.Length, p.LeftRatio, p.RightRatio))]);

// in the DTO initializer
PatternLengthCategory = lengthCategory,
PatternRatioCategory = ratioCategory,
HasOilPattern = row.OilPatterns.Count > 0 && (revealed || query.CallerHasTournamentManagementPermission),
```

`ListTournamentsInSeasonQueryHandler`: the same `IsRevealed` argument and `Resolve` call inside the row projection.

`TournamentDetailDto`, `TournamentDetailResponse` (and the mapping in `GetTournamentEndpoint`):

```csharp
/// <summary>
/// Whether a pattern is chosen. True when the pattern is revealed, or the caller manages tournaments; otherwise
/// false, so the public cannot tell.
/// </summary>
public required bool HasOilPattern { get; init; }
```

### Pattern library add

`CreateOilPatternEndpoint`: `Policies(PermissionCatalog.SetLanePattern.PolicyName);`, and name that permission in its
summary's description and 403 text.

### Tests

| Group | What it proves | Factories and mocks |
| --- | --- | --- |
| Domain | Set replaces, set again keeps one, remove clears both, update keeps saved categories while a pattern is set, shown categories for zero, one and two patterns, reveal policy | `TournamentFactory`, `OilPatternFactory` |
| Set and remove handlers (integration) | Old row deleted, unknown pattern refused, caches cleared, announcement planned once and again when the time moves, remove is idempotent | |
| Endpoints | `HandleAsync`, validators, 403 without the permission (no response body, so no Verify snapshots) | `SetTournamentOilPatternRequestFactory` (new) |
| Read handlers (integration) | A Manager sees no unrevealed pattern but gets `HasOilPattern`, a Director sees it, the public gets `false`, categories follow the pattern while hidden, cache keys differ by the new flag | |
| Create and edit | An edit neither clears nor changes the pattern, reveal time or saved categories; a season move still schedules the eviction | update `TournamentInputFactory` |
| Seeder | Webmaster and Director hold the permission, Manager does not | |

Existing tests that pass a reveal time to `Update`, or a pattern through create and edit, move to `SetOilPattern` or go.
`TournamentDetailResponseFactory` needs `HasOilPattern`; `tests/e2e/mock-api/mock-api-server.ts` needs `hasOilPattern` on
every tournament detail and the two new routes.

### Build order

Removing the `TournamentInput` fields breaks `CreateTournament.razor` and `EditTournament.razor`, so that removal lands in
the same commit as the page changes. The new endpoints, permission and read changes can land first.

## Phase 2: UI

Paths are under `src/Neba.Website.Server/` unless noted. The public tournament page does not change. Take markup and
spacing from the mockups. `@code` blocks use no `$"..."` strings.

### Shared pieces

`Tournaments/PatternCard.razor` (new). Its `.razor.css` carries the mockup's `.pattern`, `.pattern.empty` and `dl` rules.

```razor
@using System.Globalization

<div class="pattern @(IsEmpty ? "empty" : null)">
    <h3>@Title</h3>
    @if (Length is not null)
    {
        <dl>
            <div><dt>Length</dt><dd>@Length ft</dd></div>
            <div><dt>Volume</dt><dd>@Volume?.ToString("0.0", CultureInfo.InvariantCulture) mL</dd></div>
            <div>
                <dt>Ratio, left and right</dt>
                <dd>@LeftRatio?.ToString("0.0", CultureInfo.InvariantCulture) and @RightRatio?.ToString("0.0", CultureInfo.InvariantCulture)</dd>
            </div>
            @if (KegelId is { } kegelId)
            {
                <div>
                    <dt>Kegel library</dt>
                    <dd>
                        <a href="@("https://patternlibrary.kegel.net/pattern/" + kegelId)" target="_blank" rel="noopener noreferrer">
                            View pattern<span class="sr-only"> (opens in a new tab)</span>
                        </a>
                    </dd>
                </div>
            }
        </dl>
    }
    @ChildContent
</div>

@code {
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    /// <summary>Draws the dashed "nothing here yet" card.</summary>
    [Parameter]
    public bool IsEmpty { get; set; }

    [Parameter]
    public int? Length { get; set; }

    [Parameter]
    public decimal? Volume { get; set; }

    [Parameter]
    public decimal? LeftRatio { get; set; }

    [Parameter]
    public decimal? RightRatio { get; set; }

    [Parameter]
    public Guid? KegelId { get; set; }

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
```

`Tournaments/PatternCategoryFields.razor` (new):

```razor
<div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
    <div>
        <label for="length-category" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Length Category</label>
        <select id="length-category" class="neba-select" value="@LengthCategory" @onchange="ChangeLengthAsync">
            <option value="">Not specified</option>
            @foreach (var category in OilPatternCategoryOptions.LengthCategories)
            {
                <option value="@category">@category</option>
            }
        </select>
    </div>
    <div>
        <label for="ratio-category" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Ratio Category</label>
        <select id="ratio-category" class="neba-select" value="@RatioCategory" @onchange="ChangeRatioAsync">
            <option value="">Not specified</option>
            @foreach (var category in OilPatternCategoryOptions.RatioCategories)
            {
                <option value="@category">@category</option>
            }
        </select>
    </div>
</div>

@code {
    /// <summary>A category name, or empty for not specified.</summary>
    [Parameter, EditorRequired]
    public string LengthCategory { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> LengthCategoryChanged { get; set; }

    [Parameter, EditorRequired]
    public string RatioCategory { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> RatioCategoryChanged { get; set; }

    private Task ChangeLengthAsync(ChangeEventArgs e) => LengthCategoryChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty);

    private Task ChangeRatioAsync(ChangeEventArgs e) => RatioCategoryChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty);
}
```

### Pattern picker (`Tournaments/Portal/OilPatternPicker.razor`, moved)

Keep the pick and create markup, `GetValidationError`, `NewOilPatternModel` and the typed-name carry-over. Change:

- Delete the "No Pattern" button and its block, the three `Initial...` parameters, `SelectionChanged`,
  `EmitSelectionChanged`, the seeding in `OnParametersSet`, and `OilPatternSelection.cs`.
- The page now owns the choice, and renders the picker only after the library has loaded.
- The chosen pattern's strip becomes a `PatternCard`.
- The add button reads "Add to library", with the hint "This adds the pattern to NEBA's library right away. It is not set
  on this tournament until you save."

```razor
@code {
    private enum OilPatternMode { Pick, Create }

    [Parameter]
    public string? SelectedId { get; set; }

    [Parameter]
    public EventCallback<string?> SelectedIdChanged { get; set; }

    [Parameter]
    public EventCallback OnDirty { get; set; }

    [Parameter, EditorRequired]
    public IReadOnlyCollection<OilPatternSummaryResponse> Patterns { get; set; } = [];

    [Parameter, EditorRequired]
    public Func<CreateOilPatternRequest, CancellationToken, Task<ErrorOr<CreatedOilPatternResponse>>> OnCreatePatternRequestedAsync { get; set; } = default!;

    private readonly List<OilPatternSummaryResponse> _added = [];

    private IReadOnlyCollection<OilPatternSummaryResponse> AllPatterns => [.. Patterns, .. _added];

    private OilPatternSummaryResponse? SelectedPattern
        => AllPatterns.FirstOrDefault(p => p.OilPatternId == SelectedId);

    // AddNewPatternAsync ends with:
    //   _added.Add(created);
    //   _newPattern = new NewOilPatternModel();
    //   _mode = OilPatternMode.Pick;
    //   await SelectedIdChanged.InvokeAsync(created.OilPatternId);
}
```

### Portal page (`Tournaments/Portal/LanePattern.razor`, new)

```razor
@page "/tournaments/{Id}/portal/lane-pattern"
@using System.Globalization
@using ErrorOr
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.OilPatterns
@using Neba.Api.Contracts.OilPatterns.CreateOilPattern
@using Neba.Api.Contracts.OilPatterns.ListOilPatterns
@using Neba.Api.Contracts.Tournaments
@using Neba.Api.Contracts.Tournaments.GetTournament
@using Neba.Api.Contracts.Tournaments.SetTournamentOilPattern
@using Neba.Website.Server.Management
@using Neba.Website.Server.Services
@using Neba.Website.Server.Time
@attribute [Authorize(Policy = TournamentAreas.LanePatternPolicy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

@inject ApiExecutor ApiExecutor
@inject ITournamentsApi TournamentsApi
@inject IOilPatternsApi OilPatternsApi
@inject IClientTimeZoneService ClientTimeZoneService
@inject ToastService ToastService

<PageTitle>Lane Pattern - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Lane Pattern" HelpDocName="lane-pattern" />

@if (_isLoading)
{
    <NebaSkeletonLoader Type="SkeletonType.Text" Rows="6" />
}
else if (_tournament is null)
{
    <NebaAlert Severity="NotifySeverity.Error" Title="Unable to Load" Message="@_loadErrorMessage" Dismissible="false" />
}
else
{
    <div class="neba-space-y-6 max-w-xl">
        @if (_tournament.OilPatterns.Count == 0)
        {
            <PatternCard Title="No pattern chosen yet" IsEmpty="true">
                <p>@CategoriesLine</p>
            </PatternCard>
        }
        else
        {
            <p>
                @if (IsHidden)
                {
                    <strong>Hidden from bowlers</strong>
                    <text> until @RevealText.</text>
                }
                else
                {
                    <strong>Bowlers can see it.</strong>
                }
            </p>
        }

        <OilPatternPicker Patterns="@_patterns"
                          SelectedId="@_selectedId"
                          SelectedIdChanged="HandlePatternChanged"
                          OnCreatePatternRequestedAsync="CreatePatternAsync"
                          OnDirty="MarkDirty" />

        <div>
            <label for="oil-pattern-reveal" class="block text-sm font-medium text-[var(--neba-gray-700)] mb-1">Show to bowlers from</label>
            <NebaDateTimeInput id="oil-pattern-reveal" @bind-Value="_revealLocal" @bind-Value:after="MarkDirty" />
            <p class="text-sm text-[var(--neba-gray-500)]">In your local time zone. Leave blank to show the pattern as soon as you save it.</p>
        </div>

        @if (_errorMessage is not null)
        {
            <NebaAlert Severity="NotifySeverity.Error" Title="Not Saved" Message="@_errorMessage" Dismissible="false" />
        }

        <div class="flex flex-wrap gap-3">
            <button type="button" class="neba-btn neba-btn-primary lane-pattern-save" @onclick="SaveAsync" disabled="@_isBusy">Save pattern</button>
            @if (_tournament.OilPatterns.Count > 0)
            {
                <button type="button" class="neba-btn neba-btn-secondary lane-pattern-remove" @onclick="() => _isRemoveConfirmOpen = true" disabled="@_isBusy">Remove pattern</button>
            }
        </div>
    </div>

    <ConfirmActionModal IsOpen="@_isRemoveConfirmOpen"
                        Title="Remove the pattern?"
                        Message="Bowlers will see only the length and ratio categories. The pattern stays in the library."
                        ConfirmLabel="Remove pattern"
                        BusyLabel="Removing..."
                        IsBusy="@_isBusy"
                        OnConfirm="RemoveAsync"
                        OnCancel="@(() => _isRemoveConfirmOpen = false)" />
}

<DirtyFormGuard IsDirty="@_isDirty" />

@code {
    [Parameter]
    public string Id { get; set; } = string.Empty;

    private TournamentDetailResponse? _tournament;
    private IReadOnlyCollection<OilPatternSummaryResponse> _patterns = [];
    private string? _selectedId;
    private DateTime? _revealLocal;
    private DateTime? _savedRevealLocal;
    private string? _loadErrorMessage;
    private string? _errorMessage;
    private bool _isLoading = true;
    private bool _isBusy;
    private bool _isDirty;
    private bool _isRemoveConfirmOpen;

    private bool IsHidden => _tournament?.OilPatternRevealDateTime > DateTimeOffset.UtcNow;

    private string RevealText => _savedRevealLocal?.ToString("MMMM d, yyyy, h:mm tt", CultureInfo.InvariantCulture) ?? string.Empty;

    private string CategoriesLine
    {
        get
        {
            string?[] categories = [_tournament?.PatternLengthCategory, _tournament?.PatternRatioCategory];
            var known = string.Join(" and ", categories.Where(category => category is not null));

            return known.Length == 0 ? "Bowlers see no lane condition." : "Bowlers see " + known + " only.";
        }
    }

    protected override async Task OnInitializedAsync()
    {
        var patterns = await ApiExecutor.ExecuteAsync("OilPatterns", "ListOilPatterns", OilPatternsApi.ListOilPatternsAsync);

        if (!patterns.IsError)
        {
            _patterns = patterns.Value.Items;
        }

        await LoadAsync();
        _isLoading = false;
    }

    private async Task LoadAsync()
    {
        var result = await ApiExecutor.ExecuteAsync(
            "Tournaments", "GetTournamentDetail", ct => TournamentsApi.GetTournamentAsync(Id, ct));

        if (result.IsError)
        {
            _tournament = null;
            _loadErrorMessage = result.FirstError.Description;
            return;
        }

        _tournament = result.Value;
        _selectedId = _tournament.OilPatterns.FirstOrDefault()?.OilPatternId;
        _savedRevealLocal = _tournament.OilPatternRevealDateTime is { } reveal
            ? (await ClientTimeZoneService.ToLocalAsync(reveal)).DateTime
            : null;
        _revealLocal = _savedRevealLocal;
        _isDirty = false;
    }

    private void MarkDirty() => _isDirty = true;

    private void HandlePatternChanged(string? oilPatternId)
    {
        _selectedId = oilPatternId;
        MarkDirty();
    }

    private async Task<ErrorOr<CreatedOilPatternResponse>> CreatePatternAsync(CreateOilPatternRequest request, CancellationToken ct)
        => await ApiExecutor.ExecuteAsync(
            "OilPatterns", "CreateOilPattern", c => OilPatternsApi.CreateOilPatternAsync(request, c), ct);

    private async Task SaveAsync()
    {
        _errorMessage = null;

        if (_selectedId is null)
        {
            _errorMessage = "Choose a pattern first.";
            return;
        }

        _isBusy = true;

        var request = new SetTournamentOilPatternRequest
        {
            Id = Id,
            Pattern = new SetTournamentOilPatternInput
            {
                OilPatternId = _selectedId,
                RevealDateTime = _revealLocal is { } local ? await ClientTimeZoneService.ToUtcAsync(local) : null
            }
        };

        var result = await ApiExecutor.ExecuteAsync(
            "Tournaments", "SetTournamentOilPattern", ct => TournamentsApi.SetTournamentOilPatternAsync(Id, request, ct));

        if (result.IsError)
        {
            _errorMessage = result.FirstError.Description;
        }
        else
        {
            ToastService.Show("Pattern Saved", "The lane pattern was saved.", NotifySeverity.Success);
            await LoadAsync();
        }

        _isBusy = false;
    }

    private async Task RemoveAsync()
    {
        _errorMessage = null;
        _isBusy = true;

        var result = await ApiExecutor.ExecuteAsync(
            "Tournaments", "RemoveTournamentOilPattern", ct => TournamentsApi.RemoveTournamentOilPatternAsync(Id, ct));

        _isRemoveConfirmOpen = false;

        if (result.IsError)
        {
            _errorMessage = result.FirstError.Description;
        }
        else
        {
            ToastService.Show("Pattern Removed", "The lane pattern was removed.", NotifySeverity.Success);
            await LoadAsync();
        }

        _isBusy = false;
    }
}
```

### Areas and placeholders

`Tournaments/Portal/TournamentAreas.cs` (new):

```csharp
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Tournaments.Portal;

/// <summary>
/// The portal's real areas.
/// </summary>
internal static class TournamentAreas
{
    /// <summary>The value of <c>Permissions.SetLanePattern.PolicyName</c>, which an attribute cannot read.</summary>
    public const string LanePatternPolicy = "Permission:Tournaments.SetLanePattern";

    public static readonly TournamentArea LanePattern = new()
    {
        Name = "Lane Pattern",
        Group = TournamentAreaGroups.Setup,
        Path = "lane-pattern",
        Icon = "water_drop",
        Permission = Permissions.SetLanePattern
    };
}
```

- `TournamentAreaCatalog`: `Registered = [TournamentAreas.LanePattern, .. SampleAreas.All];`
- `TournamentArea`: `/// <summary>True for a sample area that is not real yet.</summary> public bool IsPlaceholder { get; init; }`
- `SampleAreas`: delete `LanePattern` and take it out of `All`; `Create` sets `IsPlaceholder = true`.
- Delete `Samples/LanePatternSample.razor`; in `Samples/OverviewSample.razor` delete the "Lane pattern" `<li>`.

`Layout/TournamentPortalSidebar.razor`: `Link` takes `area.IsPlaceholder` (false for Overview).

```razor
<span class="material-symbols-outlined" aria-hidden="true">@icon</span>
@name
@if (isPlaceholder)
{
    <span aria-hidden="true">*</span>
    <span class="sr-only">(placeholder)</span>
}

@* after the groups *@
@if (_groups.Any(group => group.Any(area => area.IsPlaceholder)))
{
    <p class="side-note" aria-hidden="true">* Placeholder, not real yet</p>
}
```

`Layout/PortalSidebar.razor.css`: `.side ::deep .side-note { padding: 14px 10px 0; font-size: 13px; }`, in the color
`.side-group` uses.

### Create page (`Tournaments/CreateTournament.razor`)

Replace the "Oil Pattern" section:

```razor
<section class="neba-space-y-4">
    <h2 class="create-tournament-section-title">Lane pattern</h2>
    <PatternCategoryFields @bind-LengthCategory="_lengthCategory" @bind-LengthCategory:after="MarkDirty"
                           @bind-RatioCategory="_ratioCategory" @bind-RatioCategory:after="MarkDirty" />
    <p class="text-sm text-[var(--neba-gray-500)]">The pattern itself is chosen later, in the Tournament Portal.</p>
</section>
```

In `@code`: add `private string _lengthCategory = string.Empty;` and `_ratioCategory`; delete `_oilPatternSelection`,
`_oilPatternRevealLocal`, `_oilPatterns`, the pattern list load, `HandleOilPatternSelectionChanged`,
`CreateOilPatternAsync` and the `IOilPatternsApi` injection. The input sends:

```csharp
PatternLengthCategory = _lengthCategory.Length == 0 ? null : _lengthCategory,
PatternRatioCategory = _ratioCategory.Length == 0 ? null : _ratioCategory,
```

### Edit page (`Tournaments/EditTournament.razor`)

The same deletions and the same two input lines. Keep `IClientTimeZoneService`, and add
`@using System.Globalization`. The section:

```razor
<section class="neba-space-y-4">
    <h2 class="create-tournament-section-title">Lane pattern</h2>

    @if (_tournament.HasOilPattern)
    {
        <dl class="flex flex-wrap gap-x-10 gap-y-2">
            <div><dt class="text-sm text-[var(--neba-gray-500)]">Length Category</dt><dd class="font-semibold">@(_tournament.PatternLengthCategory ?? "Not specified")</dd></div>
            <div><dt class="text-sm text-[var(--neba-gray-500)]">Ratio Category</dt><dd class="font-semibold">@(_tournament.PatternRatioCategory ?? "Not specified")</dd></div>
        </dl>
        <p class="text-sm text-[var(--neba-gray-500)]">These come from the chosen pattern.</p>
    }
    else
    {
        <PatternCategoryFields @bind-LengthCategory="_lengthCategory" @bind-LengthCategory:after="MarkDirty"
                               @bind-RatioCategory="_ratioCategory" @bind-RatioCategory:after="MarkDirty" />
    }

    @if (_tournament.OilPatterns.Count > 0)
    {
        @foreach (var pattern in _tournament.OilPatterns)
        {
            <PatternCard Title="@pattern.Name" Length="@pattern.Length" Volume="@pattern.Volume"
                         LeftRatio="@pattern.LeftRatio" RightRatio="@pattern.RightRatio" KegelId="@pattern.KegelId">
                <p>
                    @if (_tournament.OilPatternRevealDateTime > DateTimeOffset.UtcNow)
                    {
                        <strong>Hidden from bowlers</strong>
                        <text> until @RevealText.</text>
                    }
                    else
                    {
                        <strong>Bowlers can see it.</strong>
                    }
                </p>
            </PatternCard>
        }

        @if (_canSetPattern)
        {
            <a class="neba-btn neba-btn-secondary" href="@TournamentAreas.LanePattern.Href(Id)">Change in Tournament Portal</a>
        }
    }
    else if (_tournament.HasOilPattern)
    {
        <PatternCard Title="A pattern is chosen">
            <p>Its details show from @RevealText.</p>
        </PatternCard>
    }
    else
    {
        <PatternCard Title="No pattern chosen yet" IsEmpty="true">
            @if (_canSetPattern)
            {
                <p>Bowlers see the categories only.</p>
                <a class="neba-btn neba-btn-primary" href="@TournamentAreas.LanePattern.Href(Id)">Set pattern in Tournament Portal</a>
            }
            else
            {
                <p>A Tournament Director or Webmaster sets it in the Tournament Portal.</p>
            }
        </PatternCard>
    }
</section>
```

```csharp
private string _lengthCategory = string.Empty;
private string _ratioCategory = string.Empty;
private DateTime? _revealLocal;
private bool _canSetPattern;

[CascadingParameter]
private Task<AuthenticationState>? AuthenticationState { get; set; }

private string RevealText => _revealLocal?.ToString("MMMM d, yyyy, h:mm tt", CultureInfo.InvariantCulture) ?? string.Empty;

// in OnInitializedAsync, before the tournament loads
if (AuthenticationState is not null)
{
    _canSetPattern = (await AuthenticationState).User.HasAnyPermission([Permissions.SetLanePattern]);
}

// after it loads
_lengthCategory = _tournament.PatternLengthCategory ?? string.Empty;
_ratioCategory = _tournament.PatternRatioCategory ?? string.Empty;

if (_tournament.OilPatternRevealDateTime is { } revealUtc)
{
    _revealLocal = (await ClientTimeZoneService.ToLocalAsync(revealUtc)).DateTime;
}
```

### Docs

- `docs/help/lane-pattern.md` (new); update `create-tournament.md` and `edit-tournament.md`, with screenshots.
- `docs/policies/README.md`: a row for Set Lane Pattern.
- `docs/ubiquitous-language.md`: Oil Pattern Reveal Policy, Tournament Oil Pattern and the two category entries.
- `docs/design/tournament-portal/README.md`: decisions for one pattern per tournament, changes at any time, no flag,
  marked placeholders.
- `docs/architecture/tournament-portal.md`: placeholders are marked in the sidebar.
- `docs/go-live/v1.6.0.md` (new or added to):
  - No asterisk is left in the portal's sidebar, and `Tournaments/Portal/Samples/` is gone, before production.
  - List tournaments with two patterns and set the right one in the portal:
    `SELECT tournament_id, count(*) FROM app.tournament_oil_patterns GROUP BY tournament_id HAVING count(*) > 1;`
    (the ID is the database's own; join `app.tournaments` to name them).
  - People who gain the permission may need to sign in again.

### Tests

| Kind | What it proves |
| --- | --- |
| bUnit: `LanePatternTests` (new) | Not set and set; save sends the pattern and the time in UTC; remove asks first; API errors show; dirty tracking |
| bUnit: `OilPatternPickerTests` | Two modes; adding selects the new pattern |
| bUnit: `EditTournamentTests` | Each row and column of the table above; nothing about patterns is sent |
| bUnit: `CreateTournamentTests` | Categories only |
| bUnit: portal | The area shows only with the permission; placeholders carry the asterisk; the overview has no pattern row |
| E2E: `TournamentPortal.spec.ts` | Set, change and remove a pattern; refused without the permission; leaving with changes asks |
| E2E: create and edit specs | Updated for the new section; the edit page's button reaches the portal. The reveal date steps in `CreateTournament.spec.ts` move to the portal spec |

### Mockups

Approved 2026-12-22.

- [edit-details.html](mockups/tournament-portal-lane-pattern/edit-details.html): the lane pattern section of Edit details,
  set and not set, for a person who may set the pattern and one who may only edit.
- [portal-lane-pattern.html](mockups/tournament-portal-lane-pattern/portal-lane-pattern.html): the portal page, not set,
  adding a new pattern, and set.

## Commit plan

Each commit builds, passes its own tests and carries them. Stage files by name. End each message with the session's
attribution lines. `T/` is `src/Neba.Api/Features/Tournaments/`, `W/` is `src/Neba.Website.Server/`.

1. **Plan the Tournament Portal's lane pattern page**
   - `docs/plans/tournament-portal-lane-pattern.md`, `docs/plans/mockups/tournament-portal-lane-pattern/`
   - So the work can be picked up from the repo.
2. **Add the Set Lane Pattern permission**
   - `Permission.cs`, `SecurityRoleSeeder.cs`, their tests
   - Everything after this is guarded by it.
3. **Let a tournament set and remove its oil pattern**
   - `T/Domain/Tournament.cs` (`SetOilPattern`, `RemoveOilPattern` only), `T/Domain/TournamentPatternCategories.cs`,
     domain tests
   - Additions only, so nothing that edits a tournament changes yet. `Update` waits for commit 8.
4. **Add endpoints to set and remove a tournament's oil pattern**
   - `T/SetTournamentOilPattern/`, `T/RemoveTournamentOilPattern/`, `SetTournamentOilPattern` contracts,
     `ITournamentsApi.cs`, handler, endpoint and integration tests
   - The portal page needs them first. The integration tests prove the old row is deleted.
5. **Show an unrevealed pattern only to those who may set it**
   - `OilPatternRevealPolicy.cs`, the three read queries, endpoints and handlers, `CacheDescriptors.cs`,
     `TournamentDetailDto`, `TournamentDetailResponse`, `TournamentDetailResponseFactory`, `mock-api-server.ts`
     (`hasOilPattern`), tests. Existing tests that build the queries or call the two cache descriptors need the new
     flag: `TournamentCacheTagTests`, the get and list query tests, and the create and edit handler tests
   - The flag and the cache keys must change together, or a cached copy leaks the pattern.
6. **Mark the portal's sample areas as placeholders**
   - `W/Tournaments/Portal/TournamentArea.cs`, `Samples/SampleAreas.cs`, `W/Layout/TournamentPortalSidebar.razor`,
     `W/Layout/PortalSidebar.razor.css`, sidebar tests
   - So none reaches production unnoticed.
7. **Add the Tournament Portal's Lane Pattern page**
   - `W/Tournaments/PatternCard.razor` and its CSS, `W/Tournaments/Portal/OilPatternPicker.razor` (a new copy),
     `LanePattern.razor`, `TournamentAreas.cs`, `TournamentAreaCatalog.cs`, delete `Samples/LanePatternSample.razor` and
     drop the lane pattern from `SampleAreas.cs` and `OverviewSample.razor`, `docs/help/lane-pattern.md`,
     mock routes, bUnit and `TournamentPortal.spec.ts`
   - Staff get the new place to set a pattern before the old one goes.
8. **Stop offering the pattern on the create and edit pages**
   - `TournamentInput`, its validator, mapper and factory, create and edit commands, handlers, endpoints and summaries,
     `TournamentSeasonResolver.cs`, `Tournament.Update`, `CreateOilPatternEndpoint` and summary,
     `CreateTournament.razor`, `EditTournament.razor`, `PatternCategoryFields.razor`, delete `W/Tournaments/OilPatternPicker.razor`
     and `OilPatternSelection.cs`, unit, bUnit and e2e tests. `PreviousTournamentResolver.cs` names the old resolver in a
     comment or call; `Update` is also called by the domain event, announcement, previous tournament and tournament tests
   - The contract and both pages must change together to build.
9. **Document who sets a lane pattern and where**
   - `docs/help/create-tournament.md`, `edit-tournament.md`, screenshots, `docs/policies/README.md`,
     `docs/ubiquitous-language.md`, `docs/design/tournament-portal/README.md`, `docs/architecture/tournament-portal.md`,
     `docs/go-live/v1.6.0.md`
   - The glossary and policy pages must say who sees a pattern before the reveal (#307's "Done when").

Where the drafts above group things differently (the domain changes, the "Build order" note, the picker's move), this
order applies.
