# Tournament Portal: side cuts (#377)

Staff set which side cuts a tournament has, their ratios and which are combined, in the Tournament Portal. The Lane
Assignments page then shows who falls into each one.

## Implementing this plan

Issue #377, branch `377-feature-tournament-portal-side-cuts`, pull request into `release/v1.6.0` (the version in
`Directory.Build.props` is already 1.6.0).

### Read first

Do not read the whole file (about 1,500 lines). In order: this section; **Decisions locked in during scoping**,
including the **Confirmed page flow**; the **Commit plan**; then only the sections your commit needs (table below).

When two parts disagree: decisions first, then the code drafts, then issue #377 and other docs. When the repo and the
plan disagree on a name, the repo wins; fix the plan.

### State of the drafts

No code here has been compiled or run. Treat these as the likeliest to need a change: the EF mapping of
`TournamentSideCut`, focus handling on the Side Cuts page, and the LINQPad property names. Phase 2 cannot build before
the contracts from commits 6, 8 and 9.

### For each commit

1. Read the commit's entry and its sections.
2. Make the changes yourself, in this session.
3. Run `dotnet build`, then only that area's tests, once. Show failures, not whole logs.
   - API: `dotnet test --project tests/Neba.Api.Tests --filter-trait "Component=Tournaments"` (swap the component to
     match the tests you touched; integration tests need Docker).
   - Website: `dotnet test --project tests/Neba.Website.Tests --filter-class "*ClassName"`.
   - Browser: `npm run test:e2e -- <SpecName>.spec.ts`.
4. Fix failures. Update this file if the code differs from the draft.
5. Stage files by name, commit with the entry's subject and the session's attribution line, tick its box here and in
   **Progress**.

Run the full suite once, after the last commit.

### Do not

- Spawn subagents to build it. Agents reviewed this plan; they do not implement it.
- Work out who advances or cashes, or add fall-through.
- Add a "combined" flag or a fourth "combined" side cut: the same priority number is what combines.
- Set side cuts when the website creates a tournament, or when an already linked tournament is sent again.
- Change the management software, or send side cuts back to it.
- Lock anything else on a finished tournament (#381).
- Send birth date or gender to the website: the API works out each bowler's side cut.
- Add a way to create or edit kinds of side cut.

### Before specific commits

- **Commit 2:** if Aspire's local database is available, check that `app.side_cuts` holds exactly `Women`,
  `Super Senior` and `Senior`. The migration and starting side cuts match on those names.
- **Commit 12:** the script reads live data. Write it; do not run it with `Commit = true`. The product owner runs it
  after the deploy.

No secrets or new licenses are needed, and there is no decision still owed.

### Commit to section map

| Commit | Sections |
| --- | --- |
| 1 | None |
| 2 | Phase 1 → Domain (`TournamentSideCut`, `DisplayOrder`, range errors), Database |
| 3 | Phase 1 → Domain (`Tournament` methods, `StartingSideCuts`, `SideCutTypeChange`, errors), Tests |
| 4 | Phase 1 → Domain (`Matches`, `SideCutProfile`, `SideCutPlacement`), Tests |
| 5 | Phase 1 → Permissions |
| 6 | Phase 1 → Endpoints (three new use cases), Contracts, Tests |
| 7 | Phase 1 → Endpoints (`NewTournamentSyncJob`) |
| 8 | Phase 1 → Endpoints (`EditTournament`), Contracts; Phase 2 → Edit Tournament page |
| 9 | Phase 1 → Endpoints (`ListRegistrations`), Contracts |
| 10 | Phase 2 → Lane Assignments page, Tests, Mockups |
| 11 | Phase 2 → Portal frame, Side Cuts page, Tests, Docs, Mockups |
| 12 | Phase 1 → Database (script), Docs |
| 13 | Phase 1 → Docs; Phase 2 → Docs |
| 14 | None |

### Mockups

`docs/plans/mockups/tournament-portal-side-cuts/`: `option-1.html` is the chosen Side Cuts page (commit 11) and
`lanes.html` the Lane Assignments change (commit 10). Check the built pages against them in light, dark and phone width.
`option-2.html` and `option-3.html` were not chosen.

### Progress

- [x] 1. Add the side cuts plan and mockups.
- [x] 2. Store a tournament's side cuts.
- [x] 3. Add the rules for a tournament's side cuts.
- [x] 4. Work out which side cut a bowler is in.
- [x] 5. Add the Set Side Cuts permission.
- [x] 6. Add the side cut endpoints.
- [x] 7. Give a linked tournament its starting side cuts.
- [x] 8. Keep side cuts in step with a type change.
- [x] 9. Send each bowler's side cut with a squad's registrations.
- [x] 10. Show side cuts on Lane Assignments.
- [x] 11. Add the Side Cuts page to the Tournament Portal.
- [x] 12. Add the script for existing tournaments.
- [x] 13. Document side cuts.
- [x] 14. Run dotnet format.

## Decisions locked in during scoping

All dated 2026-12-25, from the product owner. Issue #377 was rewritten the same day to match.

### Scope

- Not critical (no money, personal data or data-loss risk), so there are no separate non-functional targets.
- Nothing works out who advances or cashes. The settings are stored and shown only.
- No change to the management software. It already calls `/legacy/tournaments/new`, which links its record to an
  existing website tournament.
- Starting side cuts are set by that link, not by creating a tournament on the website. *Supersedes* the earlier
  reading that website create sets them. Once the legacy route is removed, staff add side cuts on the Side Cuts page; website create gets no defaulting.
- Changes to side cuts never go back to the management software, which has them hard-coded.

### Rules

- A tournament has none, one or several of the defined side cuts (Women, Super Senior, Senior).
- Each has a **priority number** that staff set. A bowler belongs to the side cut with the lowest number they fit.
  *Supersedes* #377's fixed order Women, Super Senior, Senior.
- Side cuts with the same number are **combined** into one pool with one ratio. No separate combined flag.
  *Supersedes* #377's Q5 idea of a fourth "combined" side cut.
- Spots are entries divided by the ratio, rounded down.
- A tournament linked from the management software starts at 1 in 7, only when it is first linked (a re-send never changes
  side cuts), if it has no side cuts and is not finished, with priority Women, Super Senior, Senior: Singles, Non-Champions, Tournament of Champions get all three; Senior and
  Senior / Women get Women and Super Senior; Women gets Super Senior and Senior; Masters and Invitational get all three
  combined; Youth and team events get none. *Supersedes* the Software's Youth (Women) and combined 1 in 6.
- A type change brings the new type's starting side cuts, unless staff have changed them. A change from an individual
  type to a team type always deletes them and tells staff.
- The Tournament of Champions has no guaranteed Senior spot (also recorded on #315).
- Side cuts can be changed until the tournament is Completed, Truncated or Cancelled.
- A one-time script in `data-migration/` gives every non-team 2026 tournament its starting side cuts, completed ones
  included and cancelled ones left out, at 1 in 7. *Supersedes* #377's Q8 "still to be bowled". There was no 2026 Masters.

- Bowlers with no birth date or gender are counted and tagged as "Side cut unknown" on Lane Assignments.
- A side cut that can never have anyone (every super senior is a senior, so Senior at a lower number empties Super
  Senior) gets a warning on the page and still saves.
- A bowler who fits several side cuts at one priority is shown under Women first, then Super Senior, then Senior. Spots
  are not affected.
- A finished tournament's type cannot change. The rest of the finished-tournament lock is #381, not this plan.
- Default taken: changes to a tournament's side cuts are not audited, as sponsor changes are not.
- Default taken: a type change brings the new type's set only if the tournament is linked or already has side cuts.

- The sidebar does not show Side Cuts for a team tournament. The API still refuses side cuts there with 409.

### Access

- A new permission for Admin, Webmaster, Manager and Tournament Director opens the Side Cuts page and saves it.
- People who can see lane assignments see the side cut counts and colors without the new permission.

### Confirmed page flow

1. **Side Cuts page** (Setup, beside Lane Pattern): all defined side cuts in order with the tournament's ticked; a
   priority per ticked side cut (the same number combines); one ratio per separate side cut and one for the pool; one Save replaces the set;
   a note that changes do not reach the management software; read-only once the tournament is finished.
2. **Lane Assignments page:** gets the squad's side cuts with its bowlers. Counts per side cut, with a Combined total
   above a smaller breakdown when combined, then how many have an unknown side cut (no birth date or gender). Each bowler's
   row has their side cut's color and name. The public lane list does not change.
3. **Link from the Software, or change type:** starting side cuts are set with no extra screen. Website create sets none.

Mock the Side Cuts page up in a few different ways; the product owner has no layout in mind.

### Left for the advancement work

When too few enter a side cut to earn a spot, the management software counts them in a later side cut they fit. On the
website that is the next higher priority number they fit.

## Phase 1: API

Namespaces and usings follow each file's neighbors. Test rules are in `CLAUDE.md`.

### Domain (`src/Neba.Api/Features/Tournaments/Domain`)

`TournamentSideCut.cs` (new):

```csharp
/// <summary>A side cut a tournament has. Side cuts that share a priority are combined into one pool.</summary>
public sealed class TournamentSideCut
{
    public const int MaxPriority = 100;
    public const int MaxRatio = 100;

    internal Tournament Tournament { get; init; } = null!;

    public required SideCutId SideCutId { get; init; }

    internal SideCut SideCut { get; init; } = null!;

    public int Priority { get; private set; }

    public int Ratio { get; private set; }

    internal static ErrorOr<TournamentSideCut> Create(SideCutId sideCutId, int priority, int ratio)
    {
        var check = Validate(priority, ratio);
        return check.IsError
            ? check.Errors
            : new TournamentSideCut { SideCutId = sideCutId, Priority = priority, Ratio = ratio };
    }

    internal ErrorOr<Success> Change(int priority, int ratio)
    {
        var check = Validate(priority, ratio);
        if (!check.IsError)
        {
            (Priority, Ratio) = (priority, ratio);
        }

        return check;
    }

    private static ErrorOr<Success> Validate(int priority, int ratio)
    {
        if (priority is < 1 or > MaxPriority)
        {
            return TournamentErrors.SideCutPriorityOutOfRange;
        }

        return ratio is < 1 or > MaxRatio ? TournamentErrors.SideCutRatioOutOfRange : Result.Success;
    }
}

public sealed record TournamentSideCutSetting(SideCutId SideCutId, int Priority, int Ratio);

public enum SideCutTypeChange { Unchanged, Replaced, Deleted }
```

`StartingSideCuts.cs` (new):

```csharp
internal static class StartingSideCuts
{
    public const int Ratio = 7;
    public const string Women = "Women";
    public const string SuperSenior = "Super Senior";
    public const string Senior = "Senior";

    public static IReadOnlyList<(string Name, int Priority)> For(TournamentType type)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (type == TournamentType.Singles || type == TournamentType.NonChampions
            || type == TournamentType.TournamentOfChampions)
        {
            return [(Women, 1), (SuperSenior, 2), (Senior, 3)];
        }

        if (type == TournamentType.Masters || type == TournamentType.Invitational)
        {
            return [(Women, 1), (SuperSenior, 1), (Senior, 1)];
        }

        if (type == TournamentType.Senior || type == TournamentType.SeniorAndWomen)
        {
            return [(Women, 1), (SuperSenior, 2)];
        }

        return type == TournamentType.Women ? [(SuperSenior, 1), (Senior, 2)] : [];
    }

    // A name with no defined, active side cut is left out. The caller logs it.
    public static IReadOnlyCollection<TournamentSideCutSetting> Resolve(
        TournamentType type, IReadOnlyCollection<SideCut> defined)
        =>
        [
            .. from starting in For(type)
               join sideCut in defined.Where(sideCut => sideCut.Active) on starting.Name equals sideCut.Name
               select new TournamentSideCutSetting(sideCut.Id, starting.Priority, Ratio)
        ];
}
```

`Tournament.cs` (add; the list must be a `List<T>` backing field):

```csharp
private readonly List<TournamentSideCut> _sideCuts = [];

public IReadOnlyCollection<TournamentSideCut> SideCuts => _sideCuts;

/// <summary>Completed, truncated or cancelled.</summary>
public bool IsFinished => Status != TournamentStatus.Scheduled;

public ErrorOr<Updated> SetSideCuts(IReadOnlyCollection<TournamentSideCutSetting> settings)
{
    ArgumentNullException.ThrowIfNull(settings);

    if (IsFinished)
    {
        return TournamentErrors.SideCutsLocked;
    }

    if (settings.Count > 0 && TournamentType.TeamSize > 1)
    {
        return TournamentErrors.SideCutsNotAllowedForTeam;
    }

    if (settings.DistinctBy(setting => setting.SideCutId).Count() != settings.Count)
    {
        return TournamentErrors.SideCutRepeated;
    }

    if (settings.GroupBy(setting => setting.Priority).Any(pool => pool.DistinctBy(s => s.Ratio).Count() > 1))
    {
        return TournamentErrors.CombinedSideCutRatiosDiffer;
    }

    return ApplySideCuts(settings);
}

public void UseStartingSideCuts(IReadOnlyCollection<SideCut> defined)
{
    if (!IsFinished && _sideCuts.Count == 0)
    {
        ApplySideCuts(StartingSideCuts.Resolve(TournamentType, defined));
    }
}

/// <summary>Call after <see cref="Update"/> when the type changed.</summary>
public SideCutTypeChange FollowTypeChange(TournamentType previousType, IReadOnlyCollection<SideCut> defined)
{
    ArgumentNullException.ThrowIfNull(previousType);

    if (previousType == TournamentType)
    {
        return SideCutTypeChange.Unchanged;
    }

    if (TournamentType.TeamSize > 1)
    {
        if (_sideCuts.Count == 0)
        {
            return SideCutTypeChange.Unchanged;
        }

        _sideCuts.Clear();
        return SideCutTypeChange.Deleted;
    }

    // An unlinked tournament with none gets its set when the Software links it.
    if (IsFinished || (_sideCuts.Count == 0 && LegacyId is null)
        || !HasExactly(StartingSideCuts.Resolve(previousType, defined)))
    {
        return SideCutTypeChange.Unchanged;
    }

    var next = StartingSideCuts.Resolve(TournamentType, defined);
    if (HasExactly(next))
    {
        return SideCutTypeChange.Unchanged;
    }

    ApplySideCuts(next);
    return SideCutTypeChange.Replaced;
}

private bool HasExactly(IReadOnlyCollection<TournamentSideCutSetting> settings)
    => _sideCuts.Count == settings.Count
        && _sideCuts.All(s => settings.Contains(new(s.SideCutId, s.Priority, s.Ratio)));

// Changes rows in place: removing and re-adding one key confuses EF's tracking.
private ErrorOr<Updated> ApplySideCuts(IReadOnlyCollection<TournamentSideCutSetting> settings)
{
    var added = new List<TournamentSideCut>();
    foreach (var setting in settings)
    {
        var created = TournamentSideCut.Create(setting.SideCutId, setting.Priority, setting.Ratio);
        if (created.IsError)
        {
            return created.Errors;
        }

        added.Add(created.Value);
    }

    _sideCuts.RemoveAll(existing => added.All(s => s.SideCutId != existing.SideCutId));

    foreach (var sideCut in added)
    {
        var existing = _sideCuts.Find(s => s.SideCutId == sideCut.SideCutId);
        if (existing is null)
        {
            _sideCuts.Add(sideCut);
        }
        else
        {
            existing.Change(sideCut.Priority, sideCut.Ratio);
        }
    }

    return Result.Updated;
}
```

In `Tournament.Update`, after the argument checks:

```csharp
if (IsFinished && tournamentType != TournamentType)
{
    return TournamentErrors.TournamentTypeLocked;
}
```

Existing tests that change the type of a finished tournament need a new expectation.

`TournamentErrors.cs` (codes are `Tournament.{name}`):

| Error | Kind | Description |
| --- | --- | --- |
| `SideCutsLocked` | Conflict | Side cuts cannot change once a tournament is finished. |
| `TournamentTypeLocked` | Conflict | A finished tournament's type cannot change. |
| `SideCutsNotAllowedForTeam` | Conflict | Team tournaments have no side cuts. |
| `SideCutRepeated` | Validation | A side cut is listed more than once. |
| `CombinedSideCutRatiosDiffer` | Validation | Side cuts with the same priority must have the same ratio. |
| `SideCutPriorityOutOfRange` | Validation | Priority must be from 1 to 100. |
| `SideCutRatioOutOfRange` | Validation | Ratio must be from 1 to 100. |
| `SideCutUnknown` | Validation | A side cut does not exist or is not active. |

`SideCut.cs` (add `public required int DisplayOrder { get; init; }` and):

```csharp
/// <summary>True or false, or null when the bowler's record lacks what is needed to tell.</summary>
public bool? Matches(Gender? gender, DateOnly? dateOfBirth, DateOnly onDate)
    => Combine(LogicalOperator, _criteriaGroups.Select(group =>
        Combine(group.LogicalOperator, group.Criteria.Select(c => c.Matches(gender, dateOfBirth, onDate)))));

// A method on purpose: EF would map a property of this type as a second navigation.
public IEnumerable<SideCutCriteria> AllCriteria() => _criteriaGroups.SelectMany(group => group.Criteria);

private static bool? Combine(LogicalOperator logicalOperator, IEnumerable<bool?> results)
{
    var all = results.ToList();
    if (all.Count == 0)
    {
        return false;
    }

    // And is settled by one false, Or by one true. Otherwise one unknown leaves it unknown.
    var settles = logicalOperator != LogicalOperator.And;
    if (all.Contains(settles))
    {
        return settles;
    }

    return all.Contains(null) ? null : !settles;
}

```

`SideCutCriteria.cs` (add):

```csharp
internal bool? Matches(Gender? gender, DateOnly? dateOfBirth, DateOnly onDate)
{
    if (GenderRequirement is not null)
    {
        return gender is null ? null : gender == GenderRequirement;
    }

    return dateOfBirth is { } born
        ? (MinimumAge is not { } min || born.AddYears(min) <= onDate)
            && (MaximumAge is not { } max || born.AddYears(max + 1) > onDate)
        : null;
}
```

`SideCutProfile.cs` (new). One row for each kind of bowler the side cuts tell apart, including a kind that fits none
(a man under 50 today), so the preview can say "No side cut". Women's rows come first, then men's. It drives the page's
preview and its empty side cut warning, so a new side cut needs no page change:

```csharp
internal sealed record SideCutProfile(
    Gender? Gender, int? MinimumAge, int? MaximumAge, IReadOnlyList<SideCutId> Fits)
{
    public static IReadOnlyList<SideCutProfile> For(IReadOnlyCollection<SideCut> sideCuts)
    {
        var criteria = sideCuts.SelectMany(sideCut => sideCut.AllCriteria()).ToList();

        // Every age at which someone starts or stops fitting.
        int[] limits =
        [
            .. criteria.SelectMany(c => new[] { c.MinimumAge, c.MaximumAge + 1 }).OfType<int>().Distinct().Order()
        ];
        int?[] from = [null, .. limits];
        int?[] to = [.. limits.Select(limit => (int?)(limit - 1)), null];
        Gender?[] genders = criteria.Exists(c => c.GenderRequirement is not null)
            ? [Gender.Female, Gender.Male]
            : [null];

        var onDate = new DateOnly(2000, 1, 1); // Any date: only the age matters.
        var profiles = new List<SideCutProfile>();

        for (var band = 0; band < from.Length; band++)
        {
            var born = onDate.AddYears(-(from[band] ?? to[band] ?? 30));
            var rows = genders
                .Select(gender => new SideCutProfile(gender, from[band], to[band],
                [
                    .. sideCuts.Where(s => s.Matches(gender, born, onDate) == true)
                        .OrderBy(s => s.DisplayOrder)
                        .Select(s => s.Id)
                ]))
                .ToList();

            // When gender makes no difference in a band, show one row for everyone.
            if (rows.Count == 2 && rows[0].Fits.SequenceEqual(rows[1].Fits))
            {
                rows = [rows[0] with { Gender = null }];
            }

            profiles.AddRange(rows);
        }

        // Stable sort: ages stay in order within each gender.
        return [.. profiles.OrderBy(profile => profile.Gender == Gender.Male)];
    }
}
```

`SideCutPlacement.cs` (new):

```csharp
internal readonly record struct SideCutPlacement(SideCutId? SideCutId, bool Unknown)
{
    public static SideCutPlacement Place(
        IEnumerable<TournamentSideCut> sideCuts, Gender? gender, DateOnly? dateOfBirth, DateOnly onDate)
    {
        foreach (var pool in sideCuts.GroupBy(s => s.Priority).OrderBy(pool => pool.Key))
        {
            var results = pool
                .OrderBy(s => s.SideCut.DisplayOrder)
                .Select(s => (s.SideCutId, Match: s.SideCut.Matches(gender, dateOfBirth, onDate)))
                .ToList();

            if (results.Find(r => r.Match == true) is { Match: true } found)
            {
                return new(found.SideCutId, false);
            }

            if (results.Exists(r => r.Match is null))
            {
                return new(null, true);
            }
        }

        return new(null, false);
    }
}
```

### Database

`Database/Configurations/TournamentSideCutConfiguration.cs` (new; apply it in `AppDbContext`, after the side cut configurations,
or EF renames the keys on `side_cuts`):

```csharp
builder.ToTable("tournament_side_cuts", AppDbContext.DefaultSchema);

builder.Property<int>(TournamentConfiguration.ForeignKeyName).IsRequired();
builder.Property(s => s.SideCutId).IsUlid(SideCutConfiguration.ForeignKey).IsRequired();
builder.Property(s => s.Priority).IsRequired();
builder.Property(s => s.Ratio).IsRequired();

builder.HasKey(TournamentConfiguration.ForeignKeyName, nameof(TournamentSideCut.SideCutId));

builder.HasOne(s => s.SideCut)
    .WithMany()
    .HasForeignKey(s => s.SideCutId)
    .HasPrincipalKey(sideCut => sideCut.Id)
    .OnDelete(DeleteBehavior.Restrict);
```

`TournamentConfiguration.cs`:

```csharp
builder.HasMany(tournament => tournament.SideCuts)
    .WithOne(sideCut => sideCut.Tournament)
    .HasForeignKey(ForeignKeyName)
    .OnDelete(DeleteBehavior.Cascade);
```

`SideCutConfiguration.cs`:

```csharp
builder.Property(sideCut => sideCut.DisplayOrder).IsRequired();
builder.HasIndex(sideCut => sideCut.Name).IsUnique();
```

Migration `AddTournamentSideCuts` (skill `add-ef-migration`). Add by hand after the new column:

```csharp
migrationBuilder.Sql(
    """
    UPDATE app.side_cuts SET display_order = CASE name
        WHEN 'Women' THEN 1 WHEN 'Super Senior' THEN 2 WHEN 'Senior' THEN 3 ELSE display_order END;
    """);
```

The column order is tournament, side cut, priority, ratio.

**Audit:** `TournamentSideCut` is not audited, like `SideCut` and `TournamentSponsor`, so `AuditingConfiguration` does
not change. `AuditClassificationInventoryTests` snapshots every entity type: add the line
`app | Neba.Api.Features.Tournaments.Domain.TournamentSideCut | not audited` to its `.verified.txt`.

`data-migration/v1.6.0- Side Cuts 2026.linq`: copy the connection header and `Commit = false` pattern of
`v1.6.0- Registration Port.linq`. Regenerate the connection's model after the migration and check the property names.

- Take non-team tournaments that are not Cancelled and either start in 2026, or are unfinished and already linked
  (`LegacyId` set), whatever their year: their first link has passed.
- Skip one that has any `TournamentSideCuts` row.
- Rows by type are the `StartingSideCuts` table above at ratio 7, matching side cuts by `Name`. Stop if a name is missing.
- Dump two lists (written, skipped with reason). One `SaveChanges` when `Commit`.
- Header comment: restates `StartingSideCuts`; run once, right after the deploy. A later run also fills any tournament in
  scope that staff have since emptied.

### Endpoints

`Features/Tournaments/SideCutsEndpointGroup.cs` (new): as `OilPatternsEndpointGroup`, with `"SideCuts"` and
`"side-cuts"`.

| Folder under `Features/Tournaments` | Route | Group | Success | Errors |
| --- | --- | --- | --- | --- |
| `ListSideCuts` | `Get("")` | `SideCutsEndpointGroup` | 200 `ListSideCutsResponse` | 401, 403 |
| `GetTournamentSideCuts` | `Get("{id}/side-cuts")` | `TournamentsEndpointGroup` | 200 `CollectionResponse<TournamentSideCutResponse>` | 400, 401, 403, 404 |
| `SetTournamentSideCuts` | `Put("{id}/side-cuts")` | `TournamentsEndpointGroup` | 204 | 400, 401, 403, 404, 409, 422 |

All three use `Policies(PermissionCatalog.SetSideCuts.PolicyName)`, tag `Admin`, `WithName` equal to the folder name,
and a Summary. The two GETs add `PreProcessor<NoStorePreProcessor<TRequest>>()`; `ListSideCuts` has no request, so its
`TRequest` is `EmptyRequest`. Error mapping in `Set...` copies
`SetTournamentOilPatternEndpoint` and its `TournamentMutationResultSender`.

Queries, command and DTOs, each `internal sealed record` in its use case's folder:

```csharp
// ListSideCuts
internal sealed record ListSideCutsQuery : IQuery<SideCutsDto>;

internal sealed record SideCutsDto
{
    public required IReadOnlyCollection<SideCutDto> SideCuts { get; init; }
    public required IReadOnlyList<SideCutProfile> Profiles { get; init; }
}

internal sealed record SideCutDto
{
    public required SideCutId Id { get; init; }
    public required string Name { get; init; }
    public required string Color { get; init; }
    public required int DisplayOrder { get; init; }
}

// GetTournamentSideCuts. The list is wrapped: ErrorOr cannot convert from an interface type.
internal sealed record GetTournamentSideCutsQuery : IQuery<ErrorOr<TournamentSideCutsDto>>
{
    public required TournamentId TournamentId { get; init; }
}

internal sealed record TournamentSideCutsDto
{
    public required IReadOnlyCollection<TournamentSideCutDto> SideCuts { get; init; }
}

internal sealed record TournamentSideCutDto
{
    public required SideCutId SideCutId { get; init; }
    public required int Priority { get; init; }
    public required int Ratio { get; init; }
}

// SetTournamentSideCuts: the handler is ICommandHandler<SetTournamentSideCutsCommand, Updated>.
internal sealed record SetTournamentSideCutsCommand : ICommand<Updated>
{
    public required TournamentId TournamentId { get; init; }
    public required IReadOnlyCollection<TournamentSideCutSetting> SideCuts { get; init; }
}
```

The endpoints map IDs to strings in the responses. Handlers:

```csharp
// ListSideCutsQueryHandler
var sideCuts = await appDbContext.SideCuts
    .AsNoTracking()
    .Include(s => s.CriteriaGroups).ThenInclude(g => g.Criteria)
    .Where(s => s.Active)
    .OrderBy(s => s.DisplayOrder)
    .ToListAsync(cancellationToken);

return new SideCutsDto
{
    SideCuts =
    [
        .. sideCuts.Select(s => new SideCutDto
        {
            Id = s.Id,
            Name = s.Name,
            Color = ColorTranslator.ToHtml(s.Indicator),
            DisplayOrder = s.DisplayOrder
        })
    ],
    Profiles = SideCutProfile.For(sideCuts)
};

// GetTournamentSideCutsQueryHandler
var found = await appDbContext.Tournaments
    .AsNoTracking()
    .Where(t => t.Id == query.TournamentId)
    .Select(t => new
    {
        SideCuts = t.SideCuts
            .Select(s => new TournamentSideCutDto { SideCutId = s.SideCutId, Priority = s.Priority, Ratio = s.Ratio })
            .ToList()
    })
    .SingleOrDefaultAsync(cancellationToken);

if (found is null)
{
    return TournamentErrors.TournamentNotFound(query.TournamentId);
}

return new TournamentSideCutsDto { SideCuts = found.SideCuts };

// SetTournamentSideCutsCommandHandler
var tournament = await appDbContext.Tournaments
    .Include(t => t.SideCuts)
    .SingleOrDefaultAsync(t => t.Id == command.TournamentId, cancellationToken);

if (tournament is null)
{
    return TournamentErrors.TournamentNotFound(command.TournamentId);
}

var activeIds = await appDbContext.SideCuts
    .Where(s => s.Active).Select(s => s.Id).ToListAsync(cancellationToken);

if (command.SideCuts.Any(setting => !activeIds.Contains(setting.SideCutId)))
{
    return TournamentErrors.SideCutUnknown;
}

var result = tournament.SetSideCuts(command.SideCuts);
if (result.IsError)
{
    return result.Errors;
}

await appDbContext.SaveChangesAsync(cancellationToken);
return Result.Updated;
```

Validator for `SetTournamentSideCutsRequest`: `Id` and each `SideCutId` must pass `BowlerIdFormat.IsUlid`, as in
`ListRegistrationsRequestValidator` (`Ulid.TryParse` accepts any 26 characters); `SideCuts` not null and at most 20; each
entry not null; `Priority` and `Ratio` from 1 to 100. An empty list is valid and removes all.
`GetTournamentSideCutsRequest` validates `Id` the same way. Test a 26-character non-ULID and a null entry.

A tournament that staff link by hand (the job's "Tournament link cannot be derived" alert) takes the already linked
path on its next send, so it gets no side cuts. Append to that alert's message: "Then set its side cuts on the Side Cuts
page in the Tournament Portal." Say the same in `docs/help/side-cuts.md` and `docs/go-live/v1.6.0.md`.

`Legacy/Tournaments/NewTournament.cs` (`NewTournamentSyncJob`): add `.Include(t => t.SideCuts)` to the candidate
query only, and call this once, after `ApplyLegacyId` and before that path's `SaveChangesAsync`. The
already linked path does not call it, so a re-send cannot undo staff who unticked every side cut:

```csharp
private async Task UseStartingSideCutsAsync(Tournament tournament, CancellationToken ct)
{
    var defined = await db.Set<SideCut>().ToListAsync(ct);

    if (StartingSideCuts.Resolve(tournament.TournamentType, defined).Count
        < StartingSideCuts.For(tournament.TournamentType).Count)
    {
        logger.LogStartingSideCutMissing(tournament.Id, tournament.TournamentType.Name); // New [LoggerMessage], Warning
    }

    tournament.UseStartingSideCuts(defined);
}
```

`EditTournament`:

- Command becomes `ICommand<EditTournamentResult>`; `EditTournamentResult { required bool SideCutsDeleted }`.
- Handler: add `.Include(t => t.SideCuts)`; keep `var previousType = tournament.TournamentType;` before `Update`; before
  saving:

```csharp
var sideCutChange = SideCutTypeChange.Unchanged;
if (tournament.TournamentType != previousType)
{
    var defined = await appDbContext.SideCuts.ToListAsync(cancellationToken);
    sideCutChange = tournament.FollowTypeChange(previousType, defined);
}
...
return new EditTournamentResult { SideCutsDeleted = sideCutChange == SideCutTypeChange.Deleted };
```

- Endpoint: `Endpoint<EditTournamentRequest, EditTournamentResponse>`, `Produces<EditTournamentResponse>(200)` in place
  of 204, `Send.OkAsync`. Update the Summary.

`ListRegistrations`:

- Handler: add `registration.Bowler.Gender` and `registration.Bowler.DateOfBirth` to the row projection, and load:

```csharp
var sideCuts = await appDbContext.Tournaments
    .AsNoTracking()
    .Where(t => t.Id == query.TournamentId)
    .SelectMany(t => t.SideCuts)
    .Include(s => s.SideCut).ThenInclude(c => c.CriteriaGroups).ThenInclude(g => g.Criteria)
    .ToListAsync(cancellationToken);

var squadDate = EasternTimeZone.DateOf(squad.BowlingDateTimeUtc);
```

- Per row: `var placement = SideCutPlacement.Place(sideCuts, row.Gender, row.DateOfBirth, squadDate);`, giving
  `SideCutId = placement.SideCutId` and `SideCutUnknown = placement.Unknown` on `RegistrationDto`.
- `SquadRegistrationsDto.SideCuts`: `SquadSideCutDto { SideCutId, Name, Color, Priority, Ratio, DisplayOrder }`, ordered
  by priority then display order.
- Endpoint maps the new fields. Birth date and gender stay in the handler.

### Permissions

`Contracts/Security/Permission.cs`, after `SetLanePattern`:

```csharp
/// <summary>Permission to see and change a tournament's side cuts. Held by Admin, Webmaster, Manager and
/// Tournament Director.</summary>
public static readonly Permissions SetSideCuts = new("Tournaments.SetSideCuts", "Set Side Cuts");
```

`SecurityRoleSeeder.cs`: add it after `Permissions.SetLanePattern` in all three lists.

### Contracts

```csharp
// SideCuts/ListSideCuts/SideCutResponse.cs
public sealed record SideCutResponse
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Color { get; init; }
    public required int DisplayOrder { get; init; }
}

// SideCuts/ListSideCuts/ListSideCutsResponse.cs
public sealed record ListSideCutsResponse
{
    public required IReadOnlyCollection<SideCutResponse> SideCuts { get; init; }
    public required IReadOnlyCollection<SideCutProfileResponse> Profiles { get; init; }
}

public sealed record SideCutProfileResponse
{
    public required string? Gender { get; init; }       // "Female", "Male", or null for everyone
    public required int? MinimumAge { get; init; }
    public required int? MaximumAge { get; init; }
    public required IReadOnlyCollection<string> SideCutIds { get; init; }
}

// Tournaments/GetTournamentSideCuts/TournamentSideCutResponse.cs
public sealed record TournamentSideCutResponse
{
    public required string SideCutId { get; init; }
    public required int Priority { get; init; }
    public required int Ratio { get; init; }
}

// Tournaments/SetTournamentSideCuts
public sealed record SetTournamentSideCutsRequest
{
    public required string Id { get; init; }
    public required IReadOnlyCollection<SetTournamentSideCutInput> SideCuts { get; init; }
}

public sealed record SetTournamentSideCutInput
{
    public required string SideCutId { get; init; }
    public required int Priority { get; init; }
    public required int Ratio { get; init; }
}

// Tournaments/EditTournament/EditTournamentResponse.cs
public sealed record EditTournamentResponse
{
    public required bool SideCutsDeleted { get; init; }
}

// Tournaments/ListRegistrations: added members
public required IReadOnlyCollection<SquadSideCutResponse> SideCuts { get; init; } // SquadRegistrationsResponse
public required string? SideCutId { get; init; }                                  // RegistrationResponse
public required bool SideCutUnknown { get; init; }                                // RegistrationResponse

public sealed record SquadSideCutResponse
{
    public required string SideCutId { get; init; }
    public required string Name { get; init; }
    public required string Color { get; init; }
    public required int Priority { get; init; }
    public required int Ratio { get; init; }
    public required int DisplayOrder { get; init; }
}
```

`ITournamentsApi` (each with XML docs, as its neighbors):

```csharp
[Get("/side-cuts")]
Task<IApiResponse<ListSideCutsResponse>> ListSideCutsAsync(CancellationToken cancellationToken = default);

[Get("/tournaments/{id}/side-cuts")]
Task<IApiResponse<CollectionResponse<TournamentSideCutResponse>>> GetTournamentSideCutsAsync(string id, CancellationToken cancellationToken = default);

[Put("/tournaments/{id}/side-cuts")]
Task<IApiResponse> SetTournamentSideCutsAsync(string id, SetTournamentSideCutsRequest request, CancellationToken cancellationToken = default);

// changed in commit 8, not commit 6
Task<IApiResponse<EditTournamentResponse>> EditTournamentAsync(string id, EditTournamentRequest request, CancellationToken cancellationToken = default);
```

The commit that changes `EditTournamentAsync` (8) must keep `Tournaments/EditTournament.razor` compiling and update `tests/e2e/mock-api/mock-api-server.ts`:
the edit route answers 200 with `{ "sideCutsDeleted": false }`. Commit 9 makes the registrations route return
`sideCuts`, `sideCutId` and `sideCutUnknown`, and adds the new required members to the example in
`ListRegistrationsSummary`.

### Tests

- `TournamentSideCutFactory` (new), `SideCutFactory` (`DisplayOrder`, real names), factories for each new DTO and
  response.
- Domain: every `SetSideCuts` rule; `StartingSideCuts.For` for every type; `UseStartingSideCuts`; each
  `FollowTypeChange` outcome; `Update` type lock; `Matches` (age on the birthday, unknown gender and birth date);
  `SideCutProfile.For` (today's six rows, women first, with a man under 50 fitting none; an added youth side cut adds its bands); `SideCutPlacement` with each case below.
- Named cases, from the issue's "Done when" (domain placement tests, and the bUnit preview where it applies):
  - Singles starting side cuts: a woman of 62 is in Women, a man of 62 in Super Senior, a man of 55 in Senior.
  - Senior starting side cuts: a man of 55 is in none.
  - Women 1, Super Senior 2: a woman of 65 is in Women. Super Senior 1, Women 2: she is in Super Senior.
  - Women 1, Super Senior and Senior both 2: a man of 55 and a man of 65 share one pool.
  - A tournament with no side cuts: the lanes page shows no counts and no colors (bUnit).
- Endpoints and validators: each new one; changed edit endpoint.
- Integration: the three handlers; `ListRegistrations` placement; edit to a team type; the legacy job (sets, keeps
  existing, finished skipped, a re-send changes nothing); side cuts and criteria load from the database (nothing reads criteria today); the
  migration; 401 and 403 on the three routes.

### Docs

`docs/ubiquitous-language.md` (tournament side cut, priority, ratio, combined; fix the Participation Age example),
`docs/policies/README.md`, a new decision in `docs/design/tournament-portal/README.md`, and `docs/go-live/v1.6.0.md`
(run the script once, right after the deploy, for 2026 and unfinished linked tournaments; the API and website deploy
together).

### Deferred

- Working out who advances or cashes, including fall-through.
- Live updates for a side cut change: the lane page shows it at its next load.

### Not checked

- Nothing here has been compiled.
- The three side cut names in the live database (taken from `data-migration/Website Port.linq`).
- The LINQPad model's property names.

## Phase 2: UI

All paths are under `src/Neba.Website.Server` unless they start with `tests/` or `docs/`. Markup, classes and layout
follow the mockups.

### Portal frame

`Tournaments/Portal/TournamentArea.cs`:

```csharp
/// <summary>Left out of the sidebar for a team tournament.</summary>
public bool HiddenForTeams { get; init; }
```

`TournamentAreas.cs`:

```csharp
public const string SideCutsPolicy = "Permission:Tournaments.SetSideCuts";

public static readonly TournamentArea SideCuts = new()
{
    Name = "Side Cuts",
    Group = TournamentAreaGroups.Setup,
    Path = "side-cuts",
    Icon = "groups",
    HiddenForTeams = true,
    Permission = Permissions.SetSideCuts
};
```

`TournamentAreaCatalog.cs`: register `TournamentAreas.SideCuts` after `LanePattern`, and:

```csharp
public IReadOnlyCollection<TournamentArea> VisibleTo(ClaimsPrincipal user, bool isTeamEvent = false)
    => [.. areas.Where(area => user.HasAnyPermission([area.Permission]) && !(isTeamEvent && area.HiddenForTeams))];
```

`PortalTournament.cs`: add `public required int TeamSize { get; init; }`, set from `tournament.TeamSize` in `From`.

`Layout/TournamentPortalLayout.razor`: `<TournamentPortalSidebar ... IsTeamEvent="@(_tournament?.TeamSize > 1)" />`.
`Layout/TournamentPortalSidebar.razor`: `[Parameter] public bool IsTeamEvent { get; set; }`, passed to `VisibleTo`.

### Side Cuts page: `Tournaments/Portal/SideCuts.razor` (new)

Directives and injects as `LanePattern.razor`, with `@page "/tournaments/{Id}/portal/side-cuts"`,
`[Authorize(Policy = TournamentAreas.SideCutsPolicy)]`, `<PageTitle>Side Cuts - BowlNEBA</PageTitle>` and
`<ManagementPageHeader Title="Side Cuts" HelpDocName="side-cuts" />`. Skeleton and load error blocks as there.

```razor
else if (_tournament.TeamSize > 1)
{
    <p>Team tournaments have no side cuts.</p>
}
else
{
    <div class="layout">
        <div class="neba-space-y-6">
            @if (IsFinished)
            {
                <p class="locked">This tournament is @_tournament.Status, so its side cuts cannot change.</p>
            }

            @foreach (var row in EmptyRows)
            {
                <NebaAlert Severity="NotifySeverity.Warning" Dismissible="false"
                           Title="@(row.SideCut.Name + " will never have anyone")"
                           Message="@EmptyReason(row)" />
            }

            <table class="cuts">
                <thead><tr><th>Side cut</th><th>Priority</th><th>Ratio</th></tr></thead>
                <tbody>
                    @foreach (var row in OrderedRows)
                    {
                        var pool = Pool(row);
                        <tr @key="row.SideCut.Id" class="@(row.IsChosen ? null : "off")">
                            <td>
                                <label class="name">
                                    <input @ref="row.CheckBoxElement" type="checkbox" checked="@row.IsChosen" disabled="@IsFinished"
                                           @onchange="e => SetChosen(row, e.Value is true)" />
                                    <span class="swatch" style="@("--cut:" + row.SideCut.Color)" aria-hidden="true"></span>
                                    @row.SideCut.Name
                                </label>
                                <br />
                                <span class="who">@WhoFits(row.SideCut.Id)</span>
                                @if (pool.Count > 1)
                                {
                                    <span class="phone">Combined with @pool.Where(other => other != row).Select(other => other.SideCut.Name).Humanize()</span>
                                }
                            </td>
                            @if (row.IsChosen)
                            {
                                <td>
                                    <span class="phone">Priority</span>
                                    <select @ref="row.PriorityElement" aria-label="@(row.SideCut.Name + " priority")" disabled="@IsFinished"
                                            value="@row.Priority" @onchange="e => SetPriority(row, e.Value)">
                                        @foreach (var number in Enumerable.Range(1, Math.Max(_rows.Count, row.Priority!.Value)))
                                        {
                                            <option value="@number">@number</option>
                                        }
                                    </select>
                                </td>
                            }
                            @if (!row.IsChosen)
                            {
                                <td colspan="2" class="who">Not in this tournament</td>
                            }
                            else if (pool[0] == row)
                            {
                                <td rowspan="@pool.Count" class="@(pool.Count > 1 ? "shared" : null)">
                                    @if (pool.Count > 1)
                                    {
                                        <span class="phone">Ratio for @pool.Select(member => member.SideCut.Name).Humanize(): </span>
                                    }
                                    1 in
                                    <input type="number" min="1" max="100" value="@row.Ratio" disabled="@IsFinished"
                                           aria-label="@((pool.Count > 1 ? "Combined" : row.SideCut.Name) + " ratio")"
                                           @onchange="e => SetRatio(row, e.Value)" />
                                    @if (pool.Count > 1)
                                    {
                                        <span class="who">Combined: one pool</span>
                                    }
                                </td>
                            }
                        </tr>
                    }
                </tbody>
            </table>

            <p class="note">A bowler goes to the lowest priority number they fit. Give side cuts the same number to combine them.</p>
            <p class="note">Changes here do not reach the management software.</p>

            @if (_errorMessage is not null)
            {
                <NebaAlert Severity="NotifySeverity.Error" Title="Not Saved" Message="@_errorMessage" Dismissible="false" />
            }

            @if (!IsFinished)
            {
                <button type="button" class="neba-btn neba-btn-primary side-cuts-save" @onclick="SaveAsync" disabled="@_isBusy">Save side cuts</button>
            }
        </div>

        <aside class="preview">
            <h2>Who goes where</h2>
            <ul>
                @foreach (var profile in _profiles)
                {
                    var winner = Winner(profile);
                    <li>
                        <span>@Describe(profile)</span>
                        @if (winner is null)
                        {
                            <strong>No side cut</strong>
                        }
                        else
                        {
                            <strong>
                                <span class="swatch" style="@("--cut:" + winner.SideCut.Color)" aria-hidden="true"></span>
                                @winner.SideCut.Name@(Pool(winner).Count > 1 ? " (combined)" : null)
                            </strong>
                        }
                    </li>
                }
            </ul>
        </aside>
    </div>
}

<DirtyFormGuard IsDirty="@_isDirty" />
```

```csharp
private sealed class Row
{
    public required SideCutResponse SideCut { get; init; }
    public int? Priority { get; set; } // Null: the tournament does not have this side cut.
    public bool IsChosen => Priority is not null;
    public int Ratio { get; set; }
    public ElementReference CheckBoxElement { get; set; }
    public ElementReference PriorityElement { get; set; }
}

private const int DefaultRatio = 7;

private List<Row> _rows = [];
private IReadOnlyCollection<SideCutProfileResponse> _profiles = [];

private bool IsFinished => _tournament?.Status != "Scheduled";

private IEnumerable<Row> Chosen => _rows.Where(row => row.IsChosen)
    .OrderBy(row => row.Priority).ThenBy(row => row.SideCut.DisplayOrder);

private IEnumerable<Row> OrderedRows => Chosen.Concat(
    _rows.Where(row => !row.IsChosen).OrderBy(row => row.SideCut.DisplayOrder));

private List<Row> Pool(Row row) => row.IsChosen ? [.. Chosen.Where(other => other.Priority == row.Priority)] : [];

private Row? Winner(SideCutProfileResponse profile)
    => Chosen.FirstOrDefault(row => profile.SideCutIds.Contains(row.SideCut.Id));

private IEnumerable<Row> EmptyRows => Chosen.Where(row => _profiles.All(profile => Winner(profile) != row));

private string EmptyReason(Row row)
    => "Everyone in it goes to " + _profiles
        .Where(profile => profile.SideCutIds.Contains(row.SideCut.Id))
        .Select(profile => Winner(profile)!.SideCut.Name)
        .Distinct()
        .Humanize() + " first.";

private static string Describe(SideCutProfileResponse profile)
{
    var who = profile.Gender switch { "Female" => "Woman", "Male" => "Man", _ => "Anyone" };
    var ages = Ages(profile.MinimumAge, profile.MaximumAge);

    return ages is null ? who : who + ", " + ages;
}

// The line under a side cut's name, read from the profiles it appears in.
private string WhoFits(string sideCutId)
{
    var fits = _profiles.Where(profile => profile.SideCutIds.Contains(sideCutId)).ToList();
    if (fits.Count == 0)
    {
        return string.Empty;
    }

    var gender = fits.TrueForAll(p => p.Gender == "Female") ? "Female bowlers"
        : fits.TrueForAll(p => p.Gender == "Male") ? "Male bowlers"
        : null;
    var minimum = fits.Exists(p => p.MinimumAge is null) ? null : fits.Min(p => p.MinimumAge);
    var maximum = fits.Exists(p => p.MaximumAge is null) ? null : fits.Max(p => p.MaximumAge);

    return string.Join(", ", new[] { gender, Ages(minimum, maximum) }.Where(part => part is not null));
}

private static string? Ages(int? minimum, int? maximum) => (minimum, maximum) switch
{
    (null, null) => null,
    (null, { } max) => "under " + (max + 1).ToString(CultureInfo.InvariantCulture),
    ({ } min, null) => min.ToString(CultureInfo.InvariantCulture) + " and over",
    ({ } min, { } max) => min.ToString(CultureInfo.InvariantCulture) + " to " + max.ToString(CultureInfo.InvariantCulture)
};

// Rows move when priorities change, so put focus back on the control just used.
private ElementReference? _refocus;

protected override async Task OnAfterRenderAsync(bool firstRender)
{
    if (_refocus is { } element)
    {
        _refocus = null;
        await element.FocusAsync();
    }
}

private void SetChosen(Row row, bool isChosen)
{
    _refocus = row.CheckBoxElement;
    row.Priority = null;
    if (isChosen)
    {
        row.Priority = (Chosen.Max(other => other.Priority) ?? 0) + 1; // One after the last.
        row.Ratio = DefaultRatio;
    }

    _isDirty = true;
}

private void SetPriority(Row row, object? value)
{
    if (!int.TryParse(value?.ToString(), CultureInfo.InvariantCulture, out var priority))
    {
        return;
    }

    // Joining a pool takes the pool's ratio.
    var mate = Chosen.FirstOrDefault(other => other != row && other.Priority == priority);
    _refocus = row.PriorityElement;
    row.Priority = priority;
    row.Ratio = mate?.Ratio ?? row.Ratio;
    _isDirty = true;
}

private void SetRatio(Row row, object? value)
{
    // An unreadable entry becomes 0, which Save refuses.
    var ratio = int.TryParse(value?.ToString(), CultureInfo.InvariantCulture, out var typed) ? typed : 0;
    foreach (var member in Pool(row))
    {
        member.Ratio = ratio;
    }

    _isDirty = true;
}
```

- **Load:** `ListSideCutsAsync`, `GetTournamentSideCutsAsync(Id)` and `GetTournamentAsync(Id)` at once through
  `ApiExecutor`; any failure shows the load error. One `Row` per defined side cut, chosen ones filled from the settings.
- **Save:** clear `_errorMessage`; if a chosen ratio is not 1 to 100, say "The ratio for {names} must be a number from 1 to 100."
  Otherwise send the chosen rows with `SetTournamentSideCutsAsync`. On success clear `_isDirty`, show the toast
  "Side Cuts Saved" and reload, as `LanePattern.SaveAsync` does.
- Check the tournament result first: a team tournament ignores the other two results, even failed ones, and shows the one
  line.

`SideCuts.razor.css` (new): port `side-cuts.css` from the mockup folder (`.sc-table` → `.cuts`, `.sc-panel.sc-wide` →
`.layout`, `.sc-preview` → `.preview`, and so on). Keep the stacked-layout rules at `max-width: 1100px` (below that the two
columns overlap, and the cells need `display: block !important`), and keep the preview's two fixed columns so the color
squares line up.

### Lane Assignments page

`Lanes/SquadLanesViewModel.cs`: add `public required IReadOnlyList<SquadSideCutViewModel> SideCuts { get; init; }`, and
in a new file:

```csharp
public sealed record SquadSideCutViewModel
{
    public required string Name { get; init; }
    public required string Color { get; init; }
    public required int Priority { get; init; }
    public required int DisplayOrder { get; init; }
}
```

`Lanes/RegistrationViewModel.cs`: add `string? SideCutName`, `string? SideCutColor`, `bool SideCutUnknown` (required).

`Lanes/SquadLanesMappingExtensions.cs`: look each registration's `SideCutId` up in `response.SideCuts`
(`ToDictionary(sideCut => sideCut.SideCutId)`), pass the match to `ToViewModel`, and map `SideCuts`.

`Lanes/SquadCounts.razor`, in place of the `#377` comment:

```razor
@foreach (var pool in Lanes.SideCuts.GroupBy(cut => cut.Priority).OrderBy(pool => pool.Key))
{
    var cuts = pool.OrderBy(cut => cut.DisplayOrder).ToList();
    <div class="group">
        @if (cuts.Count == 1)
        {
            <dt><span class="swatch" style="@("--cut:" + cuts[0].Color)" aria-hidden="true"></span>@cuts[0].Name</dt>
            <dd>@PaidIn(cuts[0].Name)</dd>
        }
        else
        {
            <dt>Combined</dt>
            <dd>@cuts.Sum(cut => PaidIn(cut.Name))</dd>
            <dd class="parts">
                @foreach (var cut in cuts)
                {
                    <span><span class="swatch" style="@("--cut:" + cut.Color)" aria-hidden="true"></span>@cut.Name @PaidIn(cut.Name)</span>
                }
            </dd>
        }
    </div>
}
@if (_unknown > 0)
{
    <div class="group"><dt>Side cut unknown</dt><dd>@_unknown</dd></div>
}
```

In `@code`: `_unknown = registrations.Count(r => r is { IsPaid: true, SideCutUnknown: true });` and
`PaidIn(name) => Lanes.Registrations.Count(r => r.IsPaid && r.SideCutName == name)`. CSS, in `SquadCounts.razor.css` (the neighbor `dd` rule is 19px bold, so `.parts` overrides it):

```css
.swatch {
    display: inline-block;
    width: 12px;
    height: 12px;
    margin-right: 6px;
    border: 1px solid rgb(0 0 0 / .35);
    border-radius: 3px;
    background: var(--cut);
}

dd.parts {
    display: flex;
    flex-wrap: wrap;
    gap: 4px 12px;
    font-size: 13.5px;
    font-weight: 400;
    color: var(--neba-text-muted);
}
```

`Lanes/RegistrationRow.razor`: the `li` adds `in-cut` to its class when `SideCutColor` is set, and
`style="@(Registration.SideCutColor is { } color ? "--cut:" + color : null)"`. Before the other tags:

```razor
@if (Registration.SideCutName is { } sideCut)
{
    @(" ")<span class="tag">@sideCut</span>
}
else if (Registration.SideCutUnknown)
{
    @(" ")<span class="tag">Side cut unknown</span>
}
```

`RegistrationRow.razor.css`:

```css
.row.in-cut { background: var(--cut); color: #14181f; }
.row.in-cut b, .row.in-cut .tag:not(.moved) { color: inherit; }

/* Dark: a tint and a bar, so the page does not glare. */
.dark .row.in-cut {
    background: color-mix(in srgb, var(--cut) 26%, var(--neba-surface));
    box-shadow: inset 4px 0 0 var(--cut);
    color: var(--neba-text);
}
```

### Edit Tournament page: `Tournaments/EditTournament.razor`

```razor
<InputSelect id="tournament-type" @bind-Value="_model.TournamentType" class="neba-select"
             aria-describedby="tournament-type-error" disabled="@IsFinished">
...
@if (IsFinished)
{
    <p class="text-sm text-[var(--neba-gray-500)]">The type cannot change once a tournament is @_tournament!.Status.ToLowerInvariant().</p>
}
```

```csharp
private bool IsFinished => _tournament is not null && _tournament.Status != "Scheduled";
```

After a successful save, in place of the single toast:

```csharp
if (result.Value.SideCutsDeleted)
{
    ToastService.Show("Tournament Updated",
        "Team tournaments have no side cuts, so this tournament's side cuts were deleted.", NotifySeverity.Warning);
}
else
{
    // the existing success toast
}
```

### Tests

- Factories: `SideCutResponse`, `SideCutProfileResponse`, `SquadSideCutViewModel`; new fields on the registration ones.
- `Neba.Website.Tests/Tournaments/Portal/SideCutsTests.cs` (bUnit): load; choose and unchoose; combining takes the
  pool's ratio; a ratio change covers the pool; preview rows follow priority; a man under 50 reads "No side cut"; empty warning; finished and team views;
  save request; invalid ratio; API error; dirty guard.
- Sidebar with and without a team event. `LaneAssignmentsPageTests`: counts and rows for separate, combined, unknown
  and none. Edit page: type disabled when finished; warning toast.
- Playwright: save side cuts (own mock data or `useMockLock`); changing a priority keeps keyboard focus on that list
  (rows reorder); page refused without the permission; colors and counts on the lanes page, light and dark.
- Mock routes in `tests/e2e/mock-api/mock-api-server.ts`: `GET /side-cuts`, `GET` and `PUT` on a tournament's side cuts.

### Docs

- `docs/help/side-cuts.md` (new), updates to `lane-assignments.md` and `edit-tournament.md`, and a short note in
  `docs/architecture/tournament-portal.md` on `HiddenForTeams`.
- Screenshots (skill `help-documentation`): new `tests/e2e/docs-screenshots/side-cuts.spec.ts`; rerun
  `lane-assignments.spec.ts` and `edit-tournament.spec.ts`; commit the images with the pages.

### Mockups

In `docs/plans/mockups/tournament-portal-side-cuts/`. The bar at the bottom of each switches states.

- `option-1.html` (**chosen**): a table, one row per side cut, with priority and ratio; combined rows share one ratio
  cell; the Who goes where panel beside it.
- `option-2.html`: a box per priority, in order, with move, combine and separate buttons.
- `option-3.html`: one line per side cut beside a "Who goes where" preview of four sample bowlers.
- `lanes.html`: Lane Assignments with colored rows, the Combined total, the Side cut unknown count and tag.

The owner chose option 1 with option 3's preview, and approved `lanes.html`.

## Commit plan

In order. Each commit builds and passes its own tests.

- [x] **1. Add the side cuts plan and mockups.** This file and `docs/plans/mockups/tournament-portal-side-cuts/`.
- [x] **2. Store a tournament's side cuts.** `TournamentSideCut`, its two range errors in `TournamentErrors`
  (`SideCutPriorityOutOfRange`, `SideCutRatioOutOfRange`), `SideCut.DisplayOrder`, `Tournament.SideCuts`, the
  configurations, the migration, factories, migration and load tests, the audit inventory snapshot. Schema first, since EF picks up the new
  properties as soon as they exist.
- [x] **3. Add the rules for a tournament's side cuts.** `SetSideCuts`, `StartingSideCuts`, `UseStartingSideCuts`,
  `FollowTypeChange`, the type lock in `Update`, errors, unit tests.
- [x] **4. Work out which side cut a bowler is in.** `Matches`, `SideCutPlacement`, `SideCutProfile`, unit tests.
- [x] **5. Add the Set Side Cuts permission.** `Permission.cs`, `SecurityRoleSeeder`, their tests. Before the endpoints
  that require it.
- [x] **6. Add the side cut endpoints.** The three use cases, `SideCutsEndpointGroup`, contracts, Refit methods, e2e mock
  routes, tests including 401 and 403.
- [x] **7. Give a linked tournament its starting side cuts.** `Legacy/Tournaments/NewTournament.cs` and tests.
- [x] **8. Keep side cuts in step with a type change.** `EditTournament` handler, endpoint and response; the edit page's
  locked type field and warning; the e2e mock's edit route; tests. One commit, because the response changes.
- [x] **9. Send each bowler's side cut with a squad's registrations.** `ListRegistrations`, contracts, e2e mock, tests.
- [x] **10. Show side cuts on Lane Assignments.** Counts, colored rows, tags, view models, bUnit and Playwright tests.
- [x] **11. Add the Side Cuts page to the Tournament Portal.** The page and its styles, the area, the sidebar rule for
  team events, `docs/help/side-cuts.md` (the page's Help link points at it), bUnit and Playwright tests. Last of the UI, so the sidebar never leads to a missing piece.
- [x] **12. Add the script for existing tournaments.** `data-migration/v1.6.0- Side Cuts 2026.linq` and the step in
  `docs/go-live/v1.6.0.md`.
- [x] **13. Document side cuts.** The other help pages, all screenshot specs and images, `docs/policies/README.md`, the glossary, the design guide decision,
  `docs/architecture/tournament-portal.md`.
- [x] **14. Run dotnet format.** Run `dotnet format` at the repo root and commit the files it changed, by name. If
  nothing changed, tick the box without committing.
