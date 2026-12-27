# Edit a bowling center's lanes (Management Portal)

Issue #378. Staff change which lane numbers a bowling center has, gaps included, from the center's page in the Management Portal. The save replaces the whole set of lane ranges.

## Decisions locked in during scoping

Dated 2026-12-26.

- **No USBC lane count.** The website stores only lane ranges, not a count from USBC, so there is nothing to check against. The page shows the old and new totals before saving ("60 lanes (30 pairs) → 56 lanes (28 pairs)"). No new column, no hard rule.
- **Odd/even rule stays.** A range starts on an odd lane and ends on a higher, even lane.
- **Vincent Hall Training Center** has lanes 1-3; only 1-2 are used in competition. No data script. The edit form loads the stored 1-3, and the product owner saves it as 1-2 after release. So the form must load a range that breaks a rule, and reads must not validate.
- **Management software:** staff correct both by hand for now. No Software change.
- **Past tournaments:** a lane change also changes the empty pairs and limits shown for tournaments already bowled there. Accepted.
- **Permission:** new `BowlingCenters.EditLanes`, held by Admin, Webmaster, Manager and Tournament Director. Tournament Director also gets `BowlingCenters.ViewCenters`, so Bowling Centers appears in their Management Portal (no Check address button). *Supersedes* #378's suggestion of Admin, Webmaster and Manager only.
- **Not high-stakes**, so no NFR targets.
- **Two rules not in #378:** lane numbers stop at 200 and ranges at 50, so a typo cannot draw hundreds of pairs. An unchanged save succeeds and writes nothing.
- **Screen details:** the Lanes heading has its own help button. After a failed save of unknown outcome, **Reload** closes the form and shows the stored lanes. The conflict message reads "Here are the latest lanes", as the other person may have changed the address.
- **Branch:** `release/v1.6.0`, the issue's milestone.

### Screen flow

1. **View.** The Lanes section of the center page shows the ranges and a total. A center with none says "No lanes recorded". Staff with the permission see **Edit lanes**.
2. **Edit.** The section turns into a form in place: rows of First lane, Last lane, Pin fall and Remove, with **Add range**. A center with none starts with one blank row.
3. **Running total.** Old and new totals update as staff type.
4. **Save.** A broken rule shows a message naming the range or ranges; nothing is saved. On success the section returns to view.
5. **Someone else saved first.** The save is refused, the page loads the latest and says so.
6. **Cancel or leave** with unsaved changes asks for confirmation.

Only one edit is open at a time: Edit lanes is disabled during an address check, and the reverse.

## Implementing this plan

### Read first

This file is about 1,500 lines. Do not read it all. In this order:

1. This section.
2. **Decisions locked in during scoping**, with its **Screen flow**.
3. **Commit plan**.
4. Only the sections your commit needs (map below).

When two parts disagree: decisions, then phase notes, then code drafts, then issue #378 and other docs. Where a name in this plan does not match the repo, the repo wins; fix the plan.

### State of the drafts

- **Nothing has been compiled or run.** A review checked the main names and signatures against the repo, not all of them.
- **One unproven behavior:** EF replacing a lane range that keeps the same first lane (1-3 → 1-2). Commit 5 proves it; the fallback is under "Handlers".
- Code blocks show what changes, not whole files. `using` lines and namespaces are mostly left out; follow the neighboring files.
- Branch from `release/v1.6.0`, and the pull request goes there. `Directory.Build.props` already says 1.6.0.

### Per commit

1. Read the commit's entry and its sections.
2. Make the changes yourself.
3. Run `dotnet build`, then only that area's tests (integration tests need Docker):
   - API: `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=BowlingCenters"`; for commit 3 also `"Component=Security"` and `"Component=Api.Contracts"`.
   - Website (commits 7-9): `dotnet test --project tests/Neba.Website.Tests --filter-trait "Component=Website.Management.BowlingCenters"`
   - Browser: `npx playwright test tests/e2e/BowlingCenterLanes.spec.ts` (commit 8). For commit 6, run `BowlingCenterRecords`, `ManagementPortal`, `AddressSaveRefusals` and `AddressUnsavedChanges`.
4. Show failures, not whole logs. Fix them.
5. If the code drifted from the plan, update the plan.
6. Stage files by name, commit with the subject and the session's attribution lines, tick the box.

Run the full suite once, after commit 11.

### Do not

- Spawn subagents to build it (agents were for planning).
- Add a USBC lane count field or a hard total check.
- Relax the odd/even rule, or add validation when lanes are read.
- Add a migration, a data script, a Software (nebamgmt-v3) change, or per-tournament lane history.
- Add a lane diagram, or anything else the mockup does not show.

### Commit to section map

Headings that appear inside code blocks (the help page, the go-live entry) are file content, not plan sections.

| Commit | Sections |
|---|---|
| 1 | — |
| 2 | Phase 1 > Domain (errors, `LaneConfiguration`); Tests |
| 3 | Phase 1 > Security and docs (not the go-live block); Tests |
| 4 | Phase 1 > Domain (`BowlingCenter.cs`); Tests |
| 5 | Phase 1 > Domain (`BowlingCenterErrors.cs`), Handlers, Database, Endpoints, Contracts, Tests |
| 6 | Phase 2 > End-to-end mock and spec (the mock parts) |
| 7 | Phase 2 > Components (`LaneTotals.cs`), Pages, bUnit tests |
| 8 | Phase 2 > Components, Pages, bUnit tests, End-to-end mock and spec (the spec) |
| 9 | Phase 2 > Help, Pages (the `HelpButton`) |
| 10 | Phase 1 > Security and docs (the go-live block) |
| 11 | — |

### Mockup

[`mockups/bowling-center-lanes/edit-lanes.html`](mockups/bowling-center-lanes/edit-lanes.html), confirmed 2026-12-26. Commits 7-9 follow it. The stated differences are under Phase 2 > Mockups.

### Progress

Resume at the first unchecked box.

- [x] 1. Add the plan for editing a bowling center's lanes
- [x] 2. Name the ranges in lane rule errors
- [x] 3. Add the permission to edit bowling center lanes
- [x] 4. Let a bowling center's lanes be replaced
- [x] 5. Add the endpoint that saves a center's lanes
- [x] 6. Add the lane save to the end-to-end mock
- [x] 7. Show lane totals on the center page
- [x] 8. Edit a bowling center's lanes on its page
- [x] 9. Add help for editing lanes
- [x] 10. Add the lane steps to the v1.6.0 go-live checklist
- [x] 11. Run `dotnet format`

## Phase 1: API

No migration, no new table, no Software change. One new write: `PUT /bowling-centers/{certificationNumber}/lanes`. The existing `GET /bowling-centers/records/{certificationNumber}` already returns ranges and version.

Not yet compiled or run. The part most likely to need a change is marked **Unverified**.

### Domain (`src/Neba.Api/Features/BowlingCenters/Domain/`)

`BowlingCenter.cs`: replace the `Lanes` auto-property and add the method.

```csharp
/// <summary>The lane configuration. Change it only through <see cref="ReconfigureLanes"/>.</summary>
// Same two SuppressMessage attributes as Address, naming ReconfigureLanes.
public LaneConfiguration Lanes
{
    get => _lanes;
    init => _lanes = value;
}

private LaneConfiguration _lanes = null!;

/// <summary>Replaces every lane range. An equal set leaves the current one in place.</summary>
internal ErrorOr<Success> ReconfigureLanes(IReadOnlyCollection<LaneRange> ranges)
{
    var configuration = LaneConfiguration.Create(ranges);

    if (configuration.IsError)
    {
        return configuration.Errors;
    }

    // A center with no range rows may load with no LaneConfiguration at all.
    if (_lanes is not null
        && configuration.Value.Ranges.SequenceEqual(_lanes.Ranges.OrderBy(range => range.StartLane)))
    {
        return Result.Success;
    }

    _lanes = configuration.Value;

    return Result.Success;
}
```

`LaneConfiguration.cs`: `Create` reports every problem.

```csharp
public static ErrorOr<LaneConfiguration> Create(IReadOnlyCollection<LaneRange> ranges)
{
    if (ranges is null || ranges.Count == 0)
    {
        return LaneConfigurationErrors.RangesRequired;
    }

    var sorted = ranges.OrderBy(range => range.StartLane).ThenBy(range => range.EndLane).ToList();
    List<Error> errors = [];
    var furthest = sorted[0];

    foreach (var next in sorted.Skip(1))
    {
        if (furthest.EndLane >= next.StartLane)
        {
            errors.Add(LaneConfigurationErrors.RangesOverlapping(furthest, next));
        }
        else if (furthest.EndLane + 1 == next.StartLane && furthest.PinFallType == next.PinFallType)
        {
            errors.Add(LaneConfigurationErrors.RangesAdjacent(furthest, next));
        }

        if (next.EndLane > furthest.EndLane)
        {
            furthest = next;
        }
    }

    if (errors.Count > 0)
    {
        return errors;
    }

    // A List, not a read-only wrapper: EF removes the replaced rows from this collection after a save.
    return new LaneConfiguration { Ranges = sorted };
}
```

`LaneConfigurationErrors.cs` (codes unchanged; `RangesRequired` unchanged):

```csharp
public static Error RangesOverlapping(LaneRange first, LaneRange second)
    => Error.Validation(
        "LaneConfiguration.Ranges.Overlapping",
        $"Ranges {first.StartLane}-{first.EndLane} and {second.StartLane}-{second.EndLane} overlap.");

public static Error RangesAdjacent(LaneRange first, LaneRange second)
    => Error.Validation(
        "LaneConfiguration.Ranges.Adjacent",
        $"Ranges {first.StartLane}-{first.EndLane} and {second.StartLane}-{second.EndLane} touch and have the same pin fall type. Enter them as one range.");
```

`LaneRangeErrors.cs` (codes unchanged). In `LaneRange.Create`, pass `startLane, endLane` to each:

```csharp
public static Error PinFallTypeRequired(int startLane, int endLane)
    => Error.Validation("LaneRange.PinFallType.Required", $"Range {startLane}-{endLane} needs a pin fall type.");

public static Error StartLaneMustBeOdd(int startLane, int endLane)
    => Error.Validation("LaneRange.StartLane.MustBeOdd", $"Range {startLane}-{endLane} must start on an odd lane.");

public static Error EndLaneMustBeEven(int startLane, int endLane)
    => Error.Validation("LaneRange.EndLane.MustBeEven", $"Range {startLane}-{endLane} must end on an even lane.");

public static Error EndLaneMustExceedStartLane(int startLane, int endLane)
    => Error.Validation("LaneRange.EndLane.MustExceedStartLane", $"Range {startLane}-{endLane} must end on a higher lane than it starts.");
```

`BowlingCenterErrors.cs`:

```csharp
public static readonly Error LanesConcurrentChange =
    Error.Conflict(
        code: "BowlingCenter.Lanes.ConcurrentChange",
        description: "The bowling center changed since it was opened. Reload and try again.");
```

### Handlers (`src/Neba.Api/Features/BowlingCenters/SaveBowlingCenterLanes/`)

`SaveBowlingCenterLanesCommand.cs`:

```csharp
internal sealed record SaveBowlingCenterLanesCommand
    : ICommand<Updated>
{
    public required string CertificationNumber { get; init; }

    public required uint Version { get; init; }

    public required IReadOnlyCollection<SaveBowlingCenterLanesCommandRange> Ranges { get; init; }
}

internal sealed record SaveBowlingCenterLanesCommandRange
{
    public required int StartLane { get; init; }

    public required int EndLane { get; init; }

    public required string PinFallType { get; init; }
}
```

`SaveBowlingCenterLanesCommandHandler.cs`:

```csharp
internal sealed class SaveBowlingCenterLanesCommandHandler(
    AppDbContext appDbContext,
    ILogger<SaveBowlingCenterLanesCommandHandler> logger)
    : ICommandHandler<SaveBowlingCenterLanesCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(
        SaveBowlingCenterLanesCommand command, CancellationToken cancellationToken)
    {
        var certificationNumber = new CertificationNumber { Value = command.CertificationNumber };

        var center = await appDbContext.BowlingCenters
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .SingleOrDefaultAsync(candidate => candidate.CertificationNumber == certificationNumber, cancellationToken);

        if (center is null)
        {
            return BowlingCenterErrors.NotFound(command.CertificationNumber);
        }

        if (center.Version != command.Version)
        {
            return BowlingCenterErrors.LanesConcurrentChange;
        }

        var ranges = command.Ranges
            .Select(range => LaneRange.Create(range.StartLane, range.EndLane, PinFallType.FromValue(range.PinFallType)))
            .ToList();

        var rangeErrors = ranges.Where(range => range.IsError).SelectMany(range => range.Errors).ToList();

        if (rangeErrors.Count > 0)
        {
            return rangeErrors;
        }

        var reconfigured = center.ReconfigureLanes([.. ranges.Select(range => range.Value)]);

        if (reconfigured.IsError)
        {
            return reconfigured.Errors;
        }

        if (!appDbContext.ChangeTracker.HasChanges())
        {
            return Result.Updated;
        }

        // The version is the center row's xmin, and lane ranges live in another table. Writing the row too
        // moves the version, so a second save from the same read is refused.
        appDbContext.Entry(center).Property(candidate => candidate.Name).IsModified = true;

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogBowlingCenterLanesSaveConflict(exception, command.CertificationNumber);
            return BowlingCenterErrors.LanesConcurrentChange;
        }

        return Result.Updated;
    }
}

internal static partial class SaveBowlingCenterLanesLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Bowling center {CertificationNumber} changed while its lanes were being saved.")]
    public static partial void LogBowlingCenterLanesSaveConflict(
        this ILogger<SaveBowlingCenterLanesCommandHandler> logger, Exception exception, string certificationNumber);
}
```

No cache to clear: only uncached queries read lanes.

**Proved by the handler tests** (no fallback needed; `Create` had to return a `List`, as EF removes from it). The original concern was replacing the owned `LaneConfiguration` when a new range keeps an old range's first lane (the key is center plus first lane), as in 1-3 → 1-2. The handler test must prove it. If EF refuses the second instance with the same key, remove the old ranges, save, then add the new ones, both inside one transaction, and record the change here. The app turns on `EnableRetryOnFailure`, so open that transaction inside `appDbContext.Database.CreateExecutionStrategy().ExecuteAsync`, load the center inside the delegate, and test with `fixture.CreateRetryingDbContext()`.

### Database

`src/Neba.Api/Database/Configurations/BowlingCenterConfiguration.cs`, comment only:

```csharp
// Optimistic concurrency token: PostgreSQL's xmin. It does not change when only a child table does.
// SaveBowlingCenterLanesCommandHandler therefore writes the center row with every lane change. Phone
// numbers have no editor yet; whoever adds one must do the same.
```

### Endpoints (same folder as the handler)

`SaveBowlingCenterLanesEndpoint.cs`:

```csharp
internal sealed class SaveBowlingCenterLanesEndpoint(
    Messaging.ICommandHandler<SaveBowlingCenterLanesCommand, Updated> commandHandler)
    : Endpoint<SaveBowlingCenterLanesRequest>
{
    public override void Configure()
    {
        Put("{certificationNumber}/lanes");
        Group<BowlingCentersEndpointGroup>();

        Options(options => options
            .WithVersionSet("BowlingCenters")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditBowlingCenterLanes.PolicyName);
        PreProcessor<NoStorePreProcessor<SaveBowlingCenterLanesRequest>>();

        Description(description => description
            .WithName("SaveBowlingCenterLanes")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(SaveBowlingCenterLanesRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new SaveBowlingCenterLanesCommand
            {
                CertificationNumber = req.CertificationNumber,
                Version = req.Lanes.Version,
                Ranges = [.. req.Lanes.Ranges.Select(range => new SaveBowlingCenterLanesCommandRange
                {
                    StartLane = range.StartLane,
                    EndLane = range.EndLane,
                    PinFallType = range.PinFallType
                })]
            }, ct);

        // Error handling: copy SaveBowlingCenterAddressEndpoint from `if (result.IsError)` to the end
        // (404, then every description as an error with 409 or 422, else 204).
    }
}
```

`SaveBowlingCenterLanesSummary.cs`:

```csharp
internal sealed class SaveBowlingCenterLanesSummary
    : Summary<SaveBowlingCenterLanesEndpoint>
{
    public SaveBowlingCenterLanesSummary()
    {
        Summary = "Saves a bowling center's lanes.";
        Description = "Replaces every lane range of the center. Requires the BowlingCenters.EditLanes permission.";

        ExampleRequest = new SaveBowlingCenterLanesRequest
        {
            CertificationNumber = "12345",
            Lanes = new SaveBowlingCenterLanesInput
            {
                Version = 1,
                Ranges =
                [
                    new LaneRangeInput { StartLane = 1, EndLane = 22, PinFallType = "FF" },
                    new LaneRangeInput { StartLane = 27, EndLane = 60, PinFallType = "FF" }
                ]
            }
        };

        Response(204, "Lanes saved.");
        Response(400, "The request is not well formed.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the BowlingCenters.EditLanes permission.");
        Response(404, "No such center.");
        Response(409, "The center changed since it was opened.");
        Response(422, "The ranges break a lane rule.");
    }
}
```

`SaveBowlingCenterLanesRequestValidator.cs`:

```csharp
internal sealed class SaveBowlingCenterLanesRequestValidator
    : Validator<SaveBowlingCenterLanesRequest>
{
    private const int MaximumLane = 200;
    private const int MaximumRanges = 50;

    public SaveBowlingCenterLanesRequestValidator()
    {
        // CertificationNumber: the two rules of SaveBowlingCenterAddressRequestValidator,
        // with error codes prefixed SaveBowlingCenterLanesRequest.

        RuleFor(r => r.Lanes)
            .NotNull()
            .WithErrorCode("SaveBowlingCenterLanesRequest.LanesRequired")
            .WithMessage("Lanes are required.");

        When(r => r.Lanes is not null, () =>
        {
            RuleFor(r => r.Lanes.Ranges)
                .NotEmpty()
                .WithErrorCode("SaveBowlingCenterLanesRequest.RangesRequired")
                .WithMessage("Enter at least one lane range.")
                .Must(ranges => ranges is null || ranges.Count <= MaximumRanges)
                .WithErrorCode("SaveBowlingCenterLanesRequest.TooManyRanges")
                .WithMessage($"A center can have at most {MaximumRanges} lane ranges.");

            // Child rules skip a null item, which would then fail in the endpoint.
            RuleForEach(r => r.Lanes.Ranges)
                .NotNull()
                .WithErrorCode("SaveBowlingCenterLanesRequest.RangeRequired")
                .WithMessage("A lane range is empty.");

            RuleForEach(r => r.Lanes.Ranges).ChildRules(range =>
            {
                range.RuleFor(x => x.StartLane)
                    .InclusiveBetween(1, MaximumLane)
                    .WithErrorCode("SaveBowlingCenterLanesRequest.StartLaneOutOfRange")
                    .WithMessage($"First lane must be from 1 to {MaximumLane}.");

                range.RuleFor(x => x.EndLane)
                    .InclusiveBetween(1, MaximumLane)
                    .WithErrorCode("SaveBowlingCenterLanesRequest.EndLaneOutOfRange")
                    .WithMessage($"Last lane must be from 1 to {MaximumLane}.");

                range.RuleFor(x => x.PinFallType)
                    .Must(value => PinFallType.List.Any(type => type.Value == value))
                    .WithErrorCode("SaveBowlingCenterLanesRequest.PinFallTypeUnknown")
                    .WithMessage("Choose a pin fall type.");
            });
        });
    }
}
```

### Contracts (`src/Neba.Api.Contracts/BowlingCenters/`)

One file per record under `SaveBowlingCenterLanes/`:

```csharp
namespace Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

/// <summary>Replaces a bowling center's lane ranges.</summary>
public sealed record SaveBowlingCenterLanesRequest
{
    /// <summary>The center's certification number.</summary>
    /// <example>12345</example>
    public required string CertificationNumber { get; init; }

    /// <summary>The lanes to save.</summary>
    public required SaveBowlingCenterLanesInput Lanes { get; init; }
}

/// <summary>The whole set of lane ranges.</summary>
public sealed record SaveBowlingCenterLanesInput
{
    /// <summary>The version read with the center.</summary>
    /// <example>1234</example>
    public required uint Version { get; init; }

    /// <summary>Every range the center has after the save.</summary>
    public required IReadOnlyCollection<LaneRangeInput> Ranges { get; init; }
}

/// <summary>A run of lanes with one pin fall type.</summary>
public sealed record LaneRangeInput
{
    /// <summary>First lane.</summary>
    /// <example>1</example>
    public required int StartLane { get; init; }

    /// <summary>Last lane.</summary>
    /// <example>24</example>
    public required int EndLane { get; init; }

    // No [OpenApiSmartEnum]: it lists names, and this takes the value.
    /// <summary>Pin fall type value: FF (free fall) or SP (string pin).</summary>
    /// <example>FF</example>
    public required string PinFallType { get; init; }
}
```

`IBowlingCentersApi.cs`:

```csharp
/// <summary>Replaces a bowling center's lanes. Requires BowlingCenters.EditLanes.</summary>
[Put("/bowling-centers/{certificationNumber}/lanes")]
Task<IApiResponse> SaveBowlingCenterLanesAsync(
    string certificationNumber, SaveBowlingCenterLanesRequest request, CancellationToken cancellationToken = default);
```

### Security and docs

`src/Neba.Api.Contracts/Security/Permission.cs` (`Permissions.List` is built by SmartEnum; nothing to add there):

```csharp
/// <summary>
/// Permission to change a bowling center's lanes. Held by Admin, Webmaster, Manager and Tournament Director.
/// </summary>
public static readonly Permissions EditBowlingCenterLanes = new("BowlingCenters.EditLanes", "Edit Bowling Center Lanes");
```

Change the `ViewBowlingCenters` summary to "Held by Admin, Webmaster, Manager and Tournament Director."

`src/Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs`:

```csharp
// Webmaster and Manager: after Permissions.VerifyBowlingCenterAddress
Permissions.EditBowlingCenterLanes,

// TournamentDirector: after Permissions.VerifyBowlerAddresses
Permissions.ViewBowlingCenters,
Permissions.EditBowlingCenterLanes,
```

`docs/policies/README.md`: add the row below, and add Tournament Director to the `Permission:BowlingCenters.ViewCenters` row.

```markdown
| `Permission:BowlingCenters.EditLanes` | Dynamic (single permission) | Caller holds `BowlingCenters.EditLanes`; Admin (through `Permissions.List`), Webmaster, Manager and Tournament Director (seeded) | `SaveBowlingCenterLanesEndpoint` (`PUT /bowling-centers/{certificationNumber}/lanes`) | — |
```

`docs/go-live/v1.6.0.md`:

```markdown
## Edit a bowling center's lanes (#378)

- [ ] After the deploy: tell Admins, Webmasters, Managers and Tournament Directors to sign in again to get
      `BowlingCenters.EditLanes`; Tournament Directors also get `BowlingCenters.ViewCenters`.
- [ ] After the deploy: open Vincent Hall Training Center and save its lanes as 1-2 (it has 1-3; 1-2 are used in
      competition).
- [ ] After the deploy: compare each open center that has hosted a tournament with its first lane and lane count in the
      management software, and correct the website where they differ.
```

### Tests

Factories in `tests/Neba.TestFactory/BowlingCenters/`:

```csharp
public static class LaneRangeInputFactory
{
    public const int ValidStartLane = 1;
    public const int ValidEndLane = 10;
    public const string ValidPinFallType = "FF";

    public static LaneRangeInput Create(int? startLane = null, int? endLane = null, string? pinFallType = null)
        => new()
        {
            StartLane = startLane ?? ValidStartLane,
            EndLane = endLane ?? ValidEndLane,
            PinFallType = pinFallType ?? ValidPinFallType
        };
}

public static class SaveBowlingCenterLanesInputFactory
{
    public const uint ValidVersion = 1234;

    public static SaveBowlingCenterLanesInput Create(uint? version = null, IReadOnlyCollection<LaneRangeInput>? ranges = null)
        => new() { Version = version ?? ValidVersion, Ranges = ranges ?? [LaneRangeInputFactory.Create()] };
}

public static class SaveBowlingCenterLanesRequestFactory
{
    public static SaveBowlingCenterLanesRequest Create(
        string? certificationNumber = null, SaveBowlingCenterLanesInput? lanes = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Lanes = lanes ?? SaveBowlingCenterLanesInputFactory.Create()
        };
}

internal static class SaveBowlingCenterLanesCommandFactory
{
    public static SaveBowlingCenterLanesCommand Create(
        string? certificationNumber = null,
        uint? version = null,
        IReadOnlyCollection<SaveBowlingCenterLanesCommandRange>? ranges = null)
        => new()
        {
            CertificationNumber = certificationNumber ?? BowlingCenterFactory.ValidCertificationNumber,
            Version = version ?? SaveBowlingCenterLanesInputFactory.ValidVersion,
            Ranges = ranges ?? [SaveBowlingCenterLanesCommandRangeFactory.Create()]
        };
}

// SaveBowlingCenterLanesCommandRangeFactory: the shape of LaneRangeInputFactory, returning the command range.
```

| Test class (`tests/Neba.Api.Tests/Features/BowlingCenters/`) | Cases |
|---|---|
| `Domain/BowlingCenterTests` | `ReconfigureLanes` replaces; keeps the same instance for an equal set given in another order; returns errors and keeps the old set |
| `Domain/LaneConfigurationTests` | messages name both ranges; a range inside a long one is caught; several problems come back together |
| `Domain/LaneRangeTests` | each message names the range |
| `SaveBowlingCenterLanes/...CommandHandlerTests` (integration, shaped like the address save's) | replace; add a gap; closed center; 1-3 (inserted by SQL) saved as 1-2; a center with no range rows (deleted by SQL) gets lanes; stale version; two lane saves from one read, the second refused; a change between load and save logs and refuses (make it with a `SaveChangesInterceptor` passed to `fixture.CreateDbContext`; this handler has no dependency to hook, unlike the address one); unchanged set leaves the version alone; bad range writes nothing; unknown center |
| `SaveBowlingCenterLanes/...EndpointTests` | command mapping; 204, 404, 409, 422 with every message |
| `SaveBowlingCenterLanes/...RequestValidatorTests` | each rule, a null range, limits at 1, 200, 201 and 50, 51 ranges |
| `SaveBowlingCenterLanes/...SummaryTests` | as the address save's |
| `BowlingCenterLanesWriteAuthorizationTests` (integration) | 401; 403 with only view or verify; success with `EditLanes` |

Update `Security/Infrastructure/SecurityRoleSeederTests` (Webmaster, Manager and Tournament Director lists) and check `Contracts/Security/PermissionsTests`.

The integration test for "two lane saves from one read" is what proves the version fix: it must fail if the `IsModified` line is removed.

### Defaults taken (correct any)

- Lane numbers are capped at 200 and ranges at 50, so a typo such as 600 cannot draw hundreds of pairs. This rule is not in #378.
- An unchanged save succeeds and writes nothing.

## Phase 2: UI

Everything happens in the Lanes section of the existing center page, `/management/bowling-centers/{CertificationNumber}`. No new page, route, list or Create button. The page's title and render mode stay.

Not yet compiled or run. The lane assignments page needs no change: it reads a center's lanes on every load.

### Changed during the build

Where these differ from the drafts below, the repo wins: dark-mode colors for field labels, row errors and red borders;
row errors are tied to their inputs; a server refusal takes focus, and Reload returns it to **Edit lanes**; the mock's
lane centers start at 1-60 (the chrome one is named Cedar Ridge Lanes); small wording additions to the help page and
go-live steps.

### Mockups

- [`mockups/bowling-center-lanes/edit-lanes.html`](mockups/bowling-center-lanes/edit-lanes.html): the center page with the lane form. The bar at the top switches between a 60-lane center, Vincent Hall, a center with no lanes, no permission, the three save outcomes and dark mode. Its colors are copied from the theme; the Blazor page uses the real classes.

Two smaller differences: the error box uses `.mgmt-note-bad`, which has no dark style, so it stays pale in dark mode (as on the address check); and both help buttons are read as "Help", as `HelpButton` fixes that label. Check the form labels in dark mode on the real page at commit 8, since `FormLabel` has a fixed gray.

The code below also differs from the mockup in one way: the labels say "(required)" (repo rule), so the lane columns are wider. The conflict message says "Here are the latest lanes" because the other person may have saved the address, not the lanes.

### Components (`src/Neba.Website.Server/Management/BowlingCenters/`)

`LaneTotals.cs`:

```csharp
using Humanizer;

namespace Neba.Website.Server.Management.BowlingCenters;

/// <summary>Lanes and pairs in a set of ranges. A lane in two ranges counts once.</summary>
internal readonly record struct LaneTotals(int Lanes)
{
    public const int MaximumLane = 200;

    public int Pairs => Lanes / 2;

    /// <summary>"60 lanes, 30 pairs", for the view and the toast.</summary>
    public string Listed => $"{"lane".ToQuantity(Lanes)}, {"pair".ToQuantity(Pairs)}";

    /// <summary>"60 lanes (30 pairs)", for the old and new totals.</summary>
    public string Compact => $"{"lane".ToQuantity(Lanes)} ({"pair".ToQuantity(Pairs)})";

    /// <summary>A range with a blank, reversed or out-of-range number is left out.</summary>
    public static LaneTotals From(IEnumerable<(int? Start, int? End)> ranges)
        => new(ranges
            .Where(range => range.Start >= 1 && range.End <= MaximumLane && range.End > range.Start)
            .SelectMany(range => Enumerable.Range(range.Start!.Value, range.End!.Value - range.Start.Value + 1))
            .Distinct()
            .Count());
}
```

`LaneRangeRow.cs`:

```csharp
using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.Website.Server.Management.BowlingCenters;

/// <summary>One editable lane range.</summary>
internal sealed class LaneRangeRow
{
    // The record returns names and the save takes values.
    public const string FreeFall = "FF";
    public const string StringPin = "SP";

    public int? StartLane { get; set; }

    public int? EndLane { get; set; }

    public string PinFall { get; set; } = FreeFall;

    public ElementReference StartInput { get; set; }

    public (int?, int?, string) Values => (StartLane, EndLane, PinFall);

    public static LaneRangeRow From(BowlingCenterRecordLaneRangeResponse range)
        => new()
        {
            StartLane = range.StartLane,
            EndLane = range.EndLane,
            PinFall = range.PinFallType == "String Pin" ? StringPin : FreeFall
        };
}
```

`LaneNotice.cs`:

```csharp
namespace Neba.Website.Server.Management.BowlingCenters;

/// <summary>Why a lane save did not go through.</summary>
public sealed record LaneNotice(string? Heading, IReadOnlyList<string> Messages, bool OfferReload = false);
```

`CenterLaneEditor.razor`:

```razor
@using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord
@using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes

<form class="lane-form" novalidate @onsubmit="SaveAsync">
    @if (Shown is { } notice)
    {
        <div class="mgmt-note mgmt-note-bad lane-notice" role="alert">
            <div>
                @if (notice.Heading is not null)
                {
                    <b>@notice.Heading</b>@(" ")
                }
                @if (notice.Messages.Count == 1)
                {
                    <span>@notice.Messages[0]</span>
                }
                else
                {
                    <ul>
                        @foreach (var message in notice.Messages)
                        {
                            <li>@message</li>
                        }
                    </ul>
                }
            </div>
            @if (notice.OfferReload)
            {
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnReload">Reload</button>
            }
        </div>
    }

    <fieldset class="lane-lock" disabled="@IsSaving">
        <ul class="lane-rows">
            @foreach (var (index, row) in _rows.Index())
            {
                var error = _rowErrors.GetValueOrDefault(row);
                <li @key="row">
                    <fieldset class="lane-row">
                        <legend class="sr-only">Range @(index + 1)</legend>
                        <div>
                            <FormLabel TValue="int?" TargetId="@("lane-start-" + index)" Required="true">First lane</FormLabel>
                            <input @ref="row.StartInput" id="lane-start-@index" class="neba-input" type="number" inputmode="numeric"
                                   @bind="row.StartLane" @bind:event="oninput" @bind:after="@(() => ChangedAsync(row))"
                                   aria-invalid="@(error is null ? "false" : "true")" />
                        </div>
                        <div>
                            <FormLabel TValue="int?" TargetId="@("lane-end-" + index)" Required="true">Last lane</FormLabel>
                            <input id="lane-end-@index" class="neba-input" type="number" inputmode="numeric"
                                   @bind="row.EndLane" @bind:event="oninput" @bind:after="@(() => ChangedAsync(row))"
                                   aria-invalid="@(error is null ? "false" : "true")" />
                        </div>
                        <div class="lane-pin">
                            <FormLabel TValue="string" TargetId="@("lane-pin-" + index)" Required="true">Pin fall</FormLabel>
                            <select id="lane-pin-@index" class="neba-select" @bind="row.PinFall"
                                    @bind:after="@(() => ChangedAsync(row))">
                                <option value="@LaneRangeRow.FreeFall">Free Fall</option>
                                <option value="@LaneRangeRow.StringPin">String Pin</option>
                            </select>
                        </div>
                        <button type="button" class="neba-btn neba-btn-secondary lane-remove" disabled="@(_rows.Count == 1)"
                                aria-label="@("Remove range " + (index + 1))" @onclick="@(() => RemoveAsync(row))">Remove</button>
                        @if (error is not null)
                        {
                            <p class="lane-error" role="alert">@error</p>
                        }
                    </fieldset>
                </li>
            }
        </ul>

        <button @ref="_addButton" type="button" class="neba-btn neba-btn-secondary lane-add"
                disabled="@(_rows.Count >= MaximumRanges)" @onclick="AddAsync">Add range</button>
    </fieldset>

    <p class="lane-change" aria-hidden="true">
        <span class="lane-was">@_saved.Compact</span>
        <span class="lane-now">→ @Current.Compact</span>
    </p>
    <p class="sr-only" role="status">Was @_saved.Compact. Now @(Current.Compact).</p>

    <div class="mgmt-actions">
        <button type="submit" class="neba-btn neba-btn-primary" disabled="@IsSaving">@(IsSaving ? "Saving..." : "Save")</button>
        <button type="button" class="neba-btn neba-btn-secondary lane-cancel" disabled="@IsSaving" @onclick="OnCancel">Cancel</button>
    </div>
</form>
```

`CenterLaneEditor.razor.cs` (the logic is here because `@code` blocks may not use interpolation):

```csharp
using Microsoft.AspNetCore.Components;

using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

namespace Neba.Website.Server.Management.BowlingCenters;

/// <summary>The form that replaces a center's lane ranges.</summary>
public sealed partial class CenterLaneEditor : ComponentBase
{
    private const int MaximumRanges = 50;

    private readonly Dictionary<LaneRangeRow, string> _rowErrors = [];
    private List<LaneRangeRow> _rows = [];
    private List<(int?, int?, string)> _initial = [];
    private LaneTotals _saved;
    private LaneRangeRow? _focusRow;
    private ElementReference _addButton;
    private bool _focusAdd;
    private bool _isDirty;
    private LaneNotice? _hiddenNotice;

    // An old server message must not sit beside the form's own messages.
    private LaneNotice? Shown => ReferenceEquals(Notice, _hiddenNotice) ? null : Notice;

    [Parameter, EditorRequired] public BowlingCenterRecordResponse Center { get; set; } = default!;
    [Parameter] public LaneNotice? Notice { get; set; }
    [Parameter] public bool IsSaving { get; set; }
    [Parameter, EditorRequired] public EventCallback<SaveBowlingCenterLanesInput> OnSave { get; set; }
    [Parameter, EditorRequired] public EventCallback OnCancel { get; set; }
    [Parameter, EditorRequired] public EventCallback OnReload { get; set; }
    [Parameter, EditorRequired] public EventCallback<bool> OnDirtyChanged { get; set; }

    private LaneTotals Current => LaneTotals.From(_rows.Select(row => (row.StartLane, row.EndLane)));

    // The page recreates the form (@key) after a reload, so reading the record once is enough.
    protected override void OnInitialized()
    {
        _rows = [.. Center.LaneRanges.Select(LaneRangeRow.From)];
        _saved = LaneTotals.From(_rows.Select(row => (row.StartLane, row.EndLane)));

        if (_rows.Count == 0)
        {
            _rows.Add(new LaneRangeRow());
        }

        _initial = [.. _rows.Select(row => row.Values)];
        _focusRow = _rows[0];
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusRow is { } row)
        {
            _focusRow = null;
            await row.StartInput.FocusAsync();
        }
        else if (_focusAdd)
        {
            _focusAdd = false;
            await _addButton.FocusAsync();
        }
    }

    private Task ChangedAsync(LaneRangeRow row)
    {
        _rowErrors.Remove(row);
        return NotifyDirtyAsync();
    }

    private Task AddAsync()
    {
        var row = new LaneRangeRow();
        _rows.Add(row);
        _focusRow = row;
        return NotifyDirtyAsync();
    }

    private Task RemoveAsync(LaneRangeRow row)
    {
        _rows.Remove(row);
        _rowErrors.Clear(); // Messages name rows by number, which just changed.
        _focusAdd = true;
        return NotifyDirtyAsync();
    }

    private Task NotifyDirtyAsync()
    {
        var isDirty = !_rows.Select(row => row.Values).SequenceEqual(_initial);

        if (isDirty == _isDirty)
        {
            return Task.CompletedTask;
        }

        _isDirty = isDirty;
        return OnDirtyChanged.InvokeAsync(isDirty);
    }

    // Only that each number is there and in range. The API checks the lane rules.
    private static string? Check(int number, LaneRangeRow row)
        => row switch
        {
            { StartLane: null } or { EndLane: null } => $"Range {number}: enter both lane numbers.",
            { StartLane: < 1 or > LaneTotals.MaximumLane } or { EndLane: < 1 or > LaneTotals.MaximumLane }
                => $"Range {number}: lane numbers must be from 1 to {LaneTotals.MaximumLane}.",
            _ => null
        };

    private async Task SaveAsync()
    {
        if (IsSaving)
        {
            return;
        }

        _rowErrors.Clear();
        _hiddenNotice = Notice;

        foreach (var (index, row) in _rows.Index())
        {
            if (Check(index + 1, row) is { } message)
            {
                _rowErrors[row] = message;
            }
        }

        if (_rowErrors.Count > 0)
        {
            _focusRow = _rows.First(_rowErrors.ContainsKey);
            return;
        }

        await OnSave.InvokeAsync(new SaveBowlingCenterLanesInput
        {
            Version = Center.Version,
            Ranges = [.. _rows.Select(row => new LaneRangeInput
            {
                StartLane = row.StartLane!.Value,
                EndLane = row.EndLane!.Value,
                PinFallType = row.PinFall
            })]
        });
    }
}
```

`CenterLaneEditor.razor.css`:

```css
.lane-lock, .lane-row { min-width: 0; margin: 0; padding: 0; border: 0; }
.lane-notice { justify-content: space-between; margin-top: 0.75rem; }
.lane-rows { display: grid; gap: 0.625rem; margin: 0.875rem 0; padding: 0; list-style: none; }
.lane-row { display: grid; grid-template-columns: minmax(0, 10rem) minmax(0, 10rem) minmax(0, 12rem) auto; gap: 0.625rem; align-items: end; }
.lane-row ::deep label { color: var(--neba-text); }
.lane-row input[aria-invalid="true"] { border-color: var(--neba-color-error); }
.lane-remove { justify-self: start; }
.lane-error { grid-column: 1 / -1; margin: 0; color: var(--neba-color-error); font-size: 0.8125rem; }
.lane-change { display: flex; flex-wrap: wrap; gap: 0.25rem 0.75rem; margin: 1rem 0 0; padding-top: 0.75rem; border-top: 2px solid var(--neba-border); font-variant-numeric: tabular-nums; }
.lane-was { color: var(--neba-text-muted); }
.lane-now { font-weight: 700; }

@media (max-width: 560px) {
    .lane-row { grid-template-columns: 1fr 1fr; padding-bottom: 0.75rem; border-bottom: 1px solid var(--neba-border); }
    .lane-pin { grid-column: 1 / -1; }
}
```

### Pages

`BowlingCenterRecord.razor`: replace the Lanes `<section>`.

```razor
<section class="mgmt-sheet mgmt-pad" aria-labelledby="lanes-title">
    <div class="record-top">
        <div class="record-heading">
            <h2 id="lanes-title">Lanes</h2>
            <HelpButton DocName="edit-bowling-center-lanes" />
        </div>
        @if (_canEditLanes && !_isEditingLanes)
        {
            <button @ref="_editLanesButton" type="button" class="neba-btn neba-btn-primary record-edit-lanes"
                    disabled="@_isChecking" @onclick="OpenLanes">Edit lanes</button>
        }
    </div>
    @if (_isEditingLanes)
    {
        <CenterLaneEditor @key="_lanesKey" Center="@_center" Notice="@_laneNotice" IsSaving="@_isSaving"
                          OnSave="SaveLanesAsync" OnCancel="CancelLanes" OnReload="ReloadLanesAsync"
                          OnDirtyChanged="@(isDirty => _lanesDirty = isDirty)" />
    }
    else if (_center.LaneRanges.Count == 0)
    {
        <p class="mgmt-muted">No lanes recorded.</p>
    }
    else
    {
        <table class="neba-table record-lanes">@* unchanged *@</table>
        <p class="record-lane-total">@ViewTotals.Listed</p>
    }
</section>
```

In the same file: add `disabled="@_isEditingLanes"` to **Check address**, and replace the guard and add a second modal.

```razor
<DirtyFormGuard IsDirty="@(_editState != AddressEditState.Clean || _lanesDirty)" />

<ConfirmActionModal IsOpen="@_isConfirmingLaneCancel" Title="Discard unsaved changes?"
                    Message="The lane changes have not been saved."
                    ConfirmLabel="Discard" CancelLabel="Keep editing"
                    OnConfirm="DiscardLanes" OnCancel="@(() => _isConfirmingLaneCancel = false)" />
```

`BowlingCenterRecord.razor.css`:

```css
.record-heading { display: flex; gap: 0.5rem; align-items: center; }
.record-lane-total { margin: 0.75rem 0 0; font-weight: 600; }
```

`BowlingCenterRecord.razor.cs`:

```csharp
// New fields
private bool _canEditLanes;
private bool _isEditingLanes;
private bool _lanesDirty;
private bool _isConfirmingLaneCancel;
private bool _focusEditLanes;
private int _lanesKey;
private LaneNotice? _laneNotice;
private ElementReference _editLanesButton;

private LaneTotals ViewTotals
    => LaneTotals.From(_center!.LaneRanges.Select(range => ((int?)range.StartLane, (int?)range.EndLane)));

// OnInitializedAsync, after _canVerify
_canEditLanes = (await Authorization.AuthorizeAsync(state.User, Permissions.EditBowlingCenterLanes.PolicyName)).Succeeded;

// OnParametersSetAsync, next to CloseForm()
CloseLanes();

// Split LoadAsync in two. LoadAsync keeps its signature (the razor binds it to "Try again").
private Task LoadAsync()
{
    _status = RecordStatus.Loading;
    return FetchAsync();
}

// The rest of today's LoadAsync, without the `_status = RecordStatus.Loading` line.
private async Task FetchAsync()

protected override async Task OnAfterRenderAsync(bool firstRender)
{
    if (_focusEditLanes && _status == RecordStatus.Loaded && !_isEditingLanes)
    {
        _focusEditLanes = false;
        await _editLanesButton.FocusAsync();
    }
}

private void OpenLanes()
{
    CloseLanes();
    _isEditingLanes = true;
    _lanesKey++;
}

private void CloseLanes()
{
    _focusEditLanes = false; // A leftover request would focus a button that is not on the page.
    _isEditingLanes = false;
    _isConfirmingLaneCancel = false;
    _lanesDirty = false;
    _laneNotice = null;
}

private void CancelLanes()
{
    if (_lanesDirty)
    {
        _isConfirmingLaneCancel = true;
        return;
    }

    DiscardLanes();
}

private void DiscardLanes()
{
    CloseLanes();
    _focusEditLanes = true;
}

private async Task ReloadLanesAsync()
{
    CloseLanes();
    await LoadAsync();
}

private async Task SaveLanesAsync(SaveBowlingCenterLanesInput input)
{
    if (_isSaving || _center is not { } center)
    {
        return;
    }

    _isSaving = true;
    _laneNotice = null;
    var request = new SaveBowlingCenterLanesRequest { CertificationNumber = center.CertificationNumber, Lanes = input };

    var result = await Executor.ExecuteAsync(
        "BowlingCenters", "SaveBowlingCenterLanes",
        ct => CentersApi.SaveBowlingCenterLanesAsync(center.CertificationNumber, request, ct),
        // A save is not cancelled: leaving the page must not leave its outcome unknown.
        CancellationToken.None);

    if (_isDisposed)
    {
        return;
    }

    if (!result.IsError)
    {
        var totals = LaneTotals.From(input.Ranges.Select(range => ((int?)range.StartLane, (int?)range.EndLane)));
        _lanesDirty = false;
        Toasts.Show("Lanes saved", $"{center.Name} has {totals.Listed}.", NotifySeverity.Success);

        // Fetch without the skeleton, with the form still up. The skeleton can outlive the load by half a second,
        // and the Edit lanes button would not be there to take focus.
        await FetchAsync();
        _isSaving = false;
        CloseLanes();
        _focusEditLanes = _status == RecordStatus.Loaded;
        return;
    }

    _isSaving = false;

    switch (result.FirstError.Type)
    {
        case ErrorType.Conflict:
            CloseLanes();
            await LoadAsync();

            if (_center is not null)
            {
                OpenLanes();
                _laneNotice = new("Someone else saved this center first.",
                    ["Here are the latest lanes. Make your changes again."]);
            }

            break;
        case ErrorType.NotFound:
            CloseLanes();
            _center = null;
            _status = RecordStatus.NotFound;
            break;
        case ErrorType.Validation:
            var reasons = result.FirstError.GetFieldErrors().Select(error => error.Reason).ToList();
            _laneNotice = new(null, reasons.Count > 0 ? reasons : [result.FirstError.Description]);
            break;
        default:
            _laneNotice = new(null, ["The save may or may not have gone through. Reload to check."], OfferReload: true);
            break;
    }
}
```

The class summary stays "One bowling center: its facts, lanes and address."

### Help

`docs/help/edit-bowling-center-lanes.md` (new):

```markdown
# Edit a bowling center's lanes

The website keeps each center's lane numbers. The Tournament Portal uses them to draw lane pairs.

## Prerequisites

| Permission | Who holds it | What it allows |
|---|---|---|
| `BowlingCenters.ViewCenters` | Admin, Webmaster, Manager, Tournament Director | See the list of centers and each record. |
| `BowlingCenters.EditLanes` | Admin, Webmaster, Manager, Tournament Director | Change a center's lanes. |

## Change the lanes

1. Open **Bowling Centers** in the Management Portal and choose the center.
2. Under **Lanes**, choose **Edit lanes**.

![A center's lanes with the Edit lanes button](images/edit-bowling-center-lanes/view.png)

3. Change the first lane, last lane or pin fall of a range. **Add range** adds one and **Remove** takes one away.
4. Check the old and new totals at the bottom.
5. Choose **Save**. **Cancel** keeps the lanes as they were.

![The lane form with two ranges](images/edit-bowling-center-lanes/form.png)

## Leave a gap

Enter the lanes on each side of the gap as two ranges. A center with lanes 1-60 that puts an arcade where lanes 23-26
were has two ranges: 1-22 and 27-60. That is 56 lanes in 28 pairs.

![A saved gap: two ranges and the total](images/edit-bowling-center-lanes/gap.png)

## Rules

- A center has at least one range.
- A range starts on an odd lane and ends on a higher, even lane.
- Ranges cannot overlap.
- Two ranges that touch and have the same pin fall must be entered as one.
- Lane numbers run from 1 to 200.

## If the save is refused

- A message names the range that breaks a rule. Fix it and save again.
- "Someone else saved this center first" means the page now shows the latest lanes. Make your change again.
- "The save may or may not have gone through": choose **Reload** and check the lanes.

![A refused save naming the range](images/edit-bowling-center-lanes/refused.png)

## What else to know

- The management software keeps its own lane count and still assigns lanes. Correct it there too.
- A change also changes the empty pairs and lane limits shown for tournaments already bowled at the center. Bowlers'
  lanes do not change.
```

`docs/help/verify-bowling-center-address.md`: add Tournament Director to the `BowlingCenters.ViewCenters` row.

`tests/e2e/docs-screenshots/edit-bowling-center-lanes.spec.ts` (new; run `npm run docs:screenshots`):

```typescript
import { test, expect } from '@playwright/test';
import path from 'node:path';
import { gotoInteractive } from '../blazor';
import { MOCK_CENTER_LANES, perProjectCertificationNumber } from '../mock-api/mock-api-server';

// Screenshots for docs/help/edit-bowling-center-lanes.md. Only the last step saves, to this run's own mock center.
const outDir = path.join('docs', 'help', 'images', 'edit-bowling-center-lanes');

test.describe('edit-bowling-center-lanes help screenshots', () => {
  test.use({ viewport: { width: 1200, height: 900 } });

  test('view, form, refused and gap', async ({ page }) => {
    // The docs run has one project, chrome, so its center is free.
    const number = perProjectCertificationNumber(MOCK_CENTER_LANES, 'chrome');
    const shot = (name: string) => page.screenshot({ path: path.join(outDir, `${name}.png`), animations: 'disabled' });
    await page.request.post(`http://localhost:5151/__mock/addresses/reset?id=${number}`);
    await page.request.post('/__test/login?permissions=BowlingCenters.ViewCenters,BowlingCenters.EditLanes');
    await gotoInteractive(page, `/management/bowling-centers/${number}`);
    await expect(page.getByRole('button', { name: 'Edit lanes' })).toBeVisible();
    await shot('view');
    await page.getByRole('button', { name: 'Edit lanes' }).click();
    await page.locator('#lane-end-0').fill('22');
    await page.getByRole('button', { name: 'Add range' }).click();
    await page.locator('#lane-start-1').fill('27');
    await page.locator('#lane-end-1').fill('60');
    await page.getByRole('button', { name: 'Save', exact: true }).scrollIntoViewIfNeeded();
    await shot('form');

    // The mock does not check lane rules, so the refused shot uses the form's own check.
    await page.locator('#lane-end-1').fill('');
    await page.getByRole('button', { name: 'Save', exact: true }).click();
    await expect(page.getByText('Range 2: enter both lane numbers.')).toBeVisible();
    await shot('refused');

    await page.locator('#lane-end-1').fill('60');
    await page.getByRole('button', { name: 'Save', exact: true }).click();
    await expect(page.locator('.record-lane-total')).toBeVisible();
    await page.getByRole('button', { name: 'Dismiss toast' }).click();
    await expect(page.locator('.neba-toast')).toHaveCount(0);
    await page.locator('.record-lane-total').scrollIntoViewIfNeeded();
    await shot('gap');
  });
});
```

### End-to-end mock and spec

`tests/e2e/mock-api/mock-addresses.ts`:

```typescript
export const MOCK_CENTER_LANES = '740'; // use perProjectCertificationNumber

// In INITIAL_CENTERS, after the Mock Save Lanes entries:
  ...E2E_PROJECT_NAMES.map((project) =>
    center(perProjectCertificationNumber(MOCK_CENTER_LANES, project),
      project === 'chrome' ? 'Cedar Ridge Lanes' : `Mock Lane Lanes ${project}`)),

function saveCenterLanes(res: ServerResponse, number: string, body: string): void {
  if (number === MOCK_CENTER_CONFLICT) return sendProblem(res, 409, 'The center changed.');
  const record = centers.get(number);
  if (!record) return sendEmpty(res, 404);

  const { lanes } = JSON.parse(body) as { lanes: { ranges: { startLane: number; endLane: number; pinFallType: string }[] } };
  record.laneRanges = lanes.ranges.map((range) => ({
    ...range, pinFallType: range.pinFallType === 'SP' ? 'String Pin' : 'Free Fall',
  }));
  record.version += 1;
  sendEmpty(res, 204);
}

// In handleAddressRequest:
  const laneSave = req.method === 'PUT' ? /^\/bowling-centers\/([^/]+)\/lanes$/.exec(pathname) : null;
  if (!isLookUp && !save && !send && !centerSave && !laneSave) return false;
  // ...and in the dispatch chain:
  else if (laneSave) saveCenterLanes(res, laneSave[1], body);
```

`tests/e2e/mock-api/mock-api-server.ts`: add `'BowlingCenters.EditLanes'` beside `'BowlingCenters.ViewCenters'` in all three lists that have it (all permissions, Manager, Webmaster), and add both to the Tournament Director role, as the seeder does.

`tests/e2e/BowlingCenterLanes.spec.ts` (new):

```typescript
import { test, expect, type Page } from '@playwright/test';
import { gotoInteractive } from './blazor';
import { MOCK_CENTER_CONFLICT, MOCK_CENTER_LANES, MOCK_CENTER_OPEN, perProjectCertificationNumber } from './mock-api/mock-api-server';

const MOCK_API = 'http://localhost:5151';

async function openLanes(page: Page, number: string): Promise<void> {
  await page.request.post('/__test/login?permissions=BowlingCenters.ViewCenters,BowlingCenters.EditLanes');
  await gotoInteractive(page, `/management/bowling-centers/${number}`);
  await page.getByRole('button', { name: 'Edit lanes' }).click();
  await expect(page.locator('#lane-end-0')).toBeVisible();
}

test('a gap is saved and shown', async ({ page }, testInfo) => {
  const number = perProjectCertificationNumber(MOCK_CENTER_LANES, testInfo.project.name);
  await page.request.post(`${MOCK_API}/__mock/addresses/reset?id=${number}`);
  await openLanes(page, number);

  await page.locator('#lane-end-0').fill('10');
  await page.getByRole('button', { name: 'Add range' }).click();
  await page.locator('#lane-start-1').fill('15');
  await page.locator('#lane-end-1').fill('24');
  await expect(page.locator('.lane-now')).toContainText('20 lanes (10 pairs)');
  await page.getByRole('button', { name: 'Save', exact: true }).click();

  await expect(page.locator('.record-lane-total')).toHaveText('20 lanes, 10 pairs');
  await expect(page.locator('.record-lanes tbody tr')).toHaveCount(2);
});

test('a refused save reloads the lanes and says so', async ({ page }) => {
  await openLanes(page, MOCK_CENTER_CONFLICT);
  await page.locator('#lane-end-0').fill('22');

  await page.getByRole('button', { name: 'Save', exact: true }).click();

  await expect(page.getByText('Someone else saved this center first.')).toBeVisible();
  await expect(page.locator('#lane-end-0')).toHaveValue('24');
});

test('leaving with unsaved lanes asks first', async ({ page }) => {
  await openLanes(page, MOCK_CENTER_OPEN);
  await page.locator('#lane-end-0').fill('22');

  await page.getByRole('link', { name: 'Back to Bowling Centers' }).click();

  await expect(page.getByText('You have unsaved changes.')).toBeVisible();
  await page.locator('.confirm-action-modal-cancel').click();
  await expect(page.locator('#lane-end-0')).toHaveValue('22');
});
```

### bUnit tests (`tests/Neba.Website.Tests/Management/BowlingCenters/`)

`CenterRecordHost.cs`, added:

```csharp
public void SignInAsLaneEditor()
    => SignIn(Permissions.ViewBowlingCenters.PolicyName, Permissions.EditBowlingCenterLanes.PolicyName);

public List<SaveBowlingCenterLanesRequest> SetupSaveLanes(string number, IApiResponse response)
{
    var requests = new List<SaveBowlingCenterLanesRequest>();
    Api.Setup(x => x.SaveBowlingCenterLanesAsync(
            number, It.IsAny<SaveBowlingCenterLanesRequest>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync((string _, SaveBowlingCenterLanesRequest request, CancellationToken _) =>
        {
            requests.Add(request);
            return response;
        });
    return requests;
}
```

| Test class | Cases |
|---|---|
| `CenterLaneEditorTests` (new) | rows and pin values from the record; one blank row for no lanes; add, remove, Remove disabled on one row, Add disabled at 50; old and new totals, with a gap, an overlap and a blank row; blank and 201 are refused with the row named and nothing sent; that refusal hides an earlier server message, and the next server message shows; 1-3 loads and is sent as it is; dirty on a change and clean again when changed back; save sends the version and `FF`/`SP` |
| `BowlingCenterRecordTests` (add) | total and "No lanes recorded"; **Edit lanes** only with the permission; each form disables the other; success toasts, shows the new lanes and focuses **Edit lanes**; success with a failed reload shows the load error, and **Try again** works; conflict reloads, reopens and says so; 422 lists every message; not found; failure offers Reload, which closes the form and loads; cancel with and without changes; the guard is dirty while lanes are |
| `LaneTotalsTests` (new) | gap, overlap counted once, blank, reversed and over 200 left out, "1 pair" |

### Defaults taken (correct any)

- The new help page has its own help button in the Lanes heading; the page header keeps the address help.
- The two pin fall choices are written into the form, since there is no list to fetch.

## Commit plan

Every commit builds and passes its own tests, and ends with the session's attribution lines. Paths below are short forms of the ones in Phase 1 and Phase 2. Tick each box as it lands.

- [x] **1. Add the plan for editing a bowling center's lanes**
  `docs/plans/bowling-center-lanes.md`, `docs/plans/mockups/bowling-center-lanes/`.
  Why: the decisions travel with the code.

- [x] **2. Name the ranges in lane rule errors**
  `LaneConfiguration.cs`, `LaneConfigurationErrors.cs`, `LaneRange.cs`, `LaneRangeErrors.cs`; `LaneConfigurationTests`, `LaneRangeTests`.
  Why: staff need to know which range to fix, and see every problem at once.

- [x] **3. Add the permission to edit bowling center lanes**
  `Permission.cs`, `SecurityRoleSeeder.cs`, `docs/policies/README.md`; `SecurityRoleSeederTests`, `PermissionsTests`.
  Why: it must exist before the endpoint asks for it. Tournament Directors also get view access here.

- [x] **4. Let a bowling center's lanes be replaced**
  `BowlingCenter.cs` (`ReconfigureLanes`, backing field); `BowlingCenterTests`.
  Why: the aggregate owns the change.

- [x] **5. Add the endpoint that saves a center's lanes**
  `Features/BowlingCenters/SaveBowlingCenterLanes/` (command, handler, validator, endpoint, summary), `BowlingCenterErrors.cs`, `BowlingCenterConfiguration.cs` (comment), the three contracts, `IBowlingCentersApi.cs`; factories; handler, endpoint, validator, summary and authorization tests.
  Why: the version fix and the same-key replacement are proved here, before any screen depends on them. Remove the `IsModified` line once to see the two-saves test fail, then restore it.

- [x] **6. Add the lane save to the end-to-end mock**
  `tests/e2e/mock-api/mock-addresses.ts`, `mock-api-server.ts`.
  Why: the page needs a route to save to before it has a form.

- [x] **7. Show lane totals on the center page**
  `LaneTotals.cs`, the view part of `BowlingCenterRecord.razor` and `.razor.css` (total, "No lanes recorded"), the `ViewTotals` property; `LaneTotalsTests`, page tests for the two.
  Why: a small change that stands alone, and the form reuses the calculation.

- [x] **8. Edit a bowling center's lanes on its page**
  `CenterLaneEditor.razor`, `.razor.cs`, `.razor.css`, `LaneRangeRow.cs`, `LaneNotice.cs`, the rest of `BowlingCenterRecord.razor`, `.razor.cs`, `.razor.css` (without the help button); `CenterRecordHost.cs`, `CenterLaneEditorTests`, `BowlingCenterRecordTests`, `tests/e2e/BowlingCenterLanes.spec.ts`.
  Why: the feature itself. Before ticking, open the page, click through it in light, dark and phone width, and run the new browser test.

- [x] **9. Add help for editing lanes**
  `docs/help/edit-bowling-center-lanes.md`, its screenshot spec and four images, `docs/help/verify-bowling-center-address.md`, the `HelpButton` in the Lanes heading.
  Why: the button and the page it opens arrive together.

- [x] **10. Add the lane steps to the v1.6.0 go-live checklist**
  `docs/go-live/v1.6.0.md`.
  Why: the sign-in, Vincent Hall and lane comparison steps happen after the deploy.

- [x] **11. Run `dotnet format`**
  Run `dotnet format` at the repo root and commit what it changes, by name. If nothing changes, tick without committing.
