# Management Portal: membership dashboard

A view-only Membership page in the Management Portal: members this year against last, who has not renewed, where members
live, and how many are new. Ticket: [#304](https://github.com/bowlneba/neba-website/issues/304) (milestone
"v1.5.0: Management Portal"). Branch `304-feature-management-portal-membership-dashboard`; PRs go to `release/v1.5.0`.

The same branch also renames the `/create-pr` skill to `/create-pull-request` and has it check the issue link.

## Implementing this plan

**Read first**, in this order: this section, "Decisions locked in during scoping", "Commit plan", then only the sections
the current commit needs (table below). Do not read the whole file: it is about 1,600 lines.

**When two parts disagree:** the decisions win, then the "not yet verified" notes, then the code drafts, then ticket
#304 and the docs. The repo wins over the plan on a name that does not match; fix the plan when you find one.

**State of the drafts:** no code has been compiled or run. Existing helper and type names were spot-checked. The chart
options and styles are the least certain part. Commits 5 to 12 depend on commits 3 and 4.

**For each commit:**

1. Read its entry in "Commit plan" and the sections the table names.
2. Make the changes in this session, with their tests.
3. Build and run that area's tests. Show failures, not whole logs.
   - Build: `dotnet build Neba.Website.slnx`
   - API and website tests: `dotnet test --filter-trait "Component=Memberships"`. Projects with no matching test exit
     with code 8 ("Zero tests ran"); read each project's summary line.
   - Changed existing tests: run them by class with `--filter-class` (role seeder, module catalog, portal policy and
     lock, `FeatureBoundaryTests`, `BowlerContactExposureTests`).
   - E2E (commits 3, 9, 10, 11, 12): `npm run test:e2e -- <spec file>`
4. Fix failures. If the code drifted from the plan, update the plan.
5. Stage that commit's files by name (never `git add -A`), commit with the subject from "Commit plan" and the
   session's attribution lines, tick the box below, and include the tick in the next commit.

**Do not:**

- Spawn subagents. The plan already holds what they would have known.
- Add a migration, an index or caching. Nothing here is cached; every endpoint sends `no-store`.
- Read the Software's tables. Read the website's `bowler_memberships` and season statistics.
- Use `EligibleTournaments`. Both tournament panels use `TotalTournaments`.
- Use `CanAccessManagementPortal` in the API, or add a sidebar group.
- Add a theme switch, exports, emails, editing or Home waiting work.
- Push or open the PR without being asked. When asked: base `release/v1.5.0`, `/pull-request-prep` first.

**Before specific commits:**

- Commit 4: if a local or read-only database is available, check the season dates (`app.seasons`, especially the
  2020-2021 one) match the season rule in the decisions. If they do not, ask the product owner. If no database is
  available, say so and go on.
- Commit 12: screenshots need the app or the e2e mock running, as the other `tests/e2e/docs-screenshots` specs do.

**Commit to section map** (Phase 1 = API sections, Phase 2 = UI sections):

| Commit | Sections |
| --- | --- |
| 1 | none |
| 2 | "The `/create-pull-request` skill" |
| 3 | Phase 1: Contracts (the permission), Security, Tests; Phase 2: Docs (policy row), Tests (mock permissions) |
| 4 | Phase 1: Domain, Tests; Phase 2: Docs (ubiquitous language) |
| 5 | Phase 1: Contracts, Shared feature code, Endpoints: the shared shape, Use cases (`ListMembershipYears`), Tests |
| 6 | Phase 1: Contracts, Shared feature code (request rules), Endpoints: the shared shape, Use cases (`GetMemberCounts`), Tests, Notes |
| 7 | Phase 1: Contracts, Endpoints: the shared shape, Use cases (`ListNonRenewals`), Tests |
| 8 | Phase 1: Contracts, Endpoints: the shared shape, Use cases (`GetFirstSeasonCounts`), Tests |
| 9 | Phase 1: Contracts; Phase 2: Tests (E2E mock) |
| 10 | Phase 2: Wiring, `MembershipModule.cs` through `MembershipDashboard.razor.css`, Docs (help), Tests, Notes |
| 11 | Phase 2: `MembershipDashboard.razor` and `.razor.cs` (lower panels), `NotRenewedList`, Tests |
| 12 | Phase 2: Docs (screenshots, design README) |

**Mockups:** `docs/plans/mockups/membership-dashboard/`. `option-2.html` (chosen) and `not-renewed.html` guide commits
10 and 11. The other two options were not chosen.

**Progress**

- [x] 1. Add the membership dashboard plan
- [x] 2. Rename create-pr to create-pull-request and check the issue link
- [x] 3. Add the Memberships.View permission
- [x] 4. Add the membership year and season rules
- [x] 5. List the membership years
- [x] 6. Count members by month and state
- [x] 7. List members who have not renewed
- [x] 8. Count first season members
- [x] 9. Add membership routes to the e2e mock
- [x] 10. Add the Membership dashboard with total, graph and states
- [x] 11. Show who has not renewed and the first season counts
- [x] 12. Document the Membership dashboard

## Decisions locked in during scoping

Dated 2026-12-11. The ticket's business rules apply as written; these add to them.

- **Not critical.** Read-only, no money, no new kind of personal data, nothing cached.
- **Permission:** new `Memberships.View` (`Permissions.ViewMemberships`). Admin, Webmaster and Manager hold it. No new role.
- **Sidebar group:** `Bowlers` (answers the ticket's open question Q1). If more membership work arrives, a Membership
  group may follow and `Bowlers` may be renamed. Do not do that now.
- **Season for a membership year:** the season that ends in that year; if none does, the season that covers it. Only 2020
  (inside the combined 2020-2021 season) needs the second rule. The season dates were checked on 2026-12-11 and match: one season per year
  (1 January to 31 December) from 1963 to 2027, plus the combined 2020-2021 season.
- **Screens:** the dashboard at `/management/membership` and a paged list at `/management/membership/not-renewed`. The
  dashboard shows the top **5** not renewed and an "All N" link.
- **Chart:** reuse Blazor-ApexCharts (`Stats/PointsRaceChart.razor` uses it). Do not port the mockup's SVG.
- **Layout:** the product owner chose `option-2.html`: type checkboxes, graph and states share one sheet.
- **Dark theme:** the page is ready for dark mode but nothing turns it on. `wwwroot/neba_theme.css` has `.dark` tokens
  and no code adds the class or reads the system setting. Take colors from theme tokens or a `.dark` rule, and check by
  adding the class in the browser. Do not build a switch or follow the system setting here (offered as a separate task).
- **Skill link check:** `/create-pull-request` only **warns** when GitHub has not linked the new PR to the branch's issue.
  It never comments on the issue and never adds `Closes #N`.
- **Defaults taken** (correct any of these):
  - The type filter in the address and the API lists the types turned **off** (`excludeType`), by `MembershipType.Value`
    (the code, which never changes). No filter means all yearly types.
  - "Today" and the current year use Eastern time.
  - The total counts memberships that have started by today (31 December for a past year), so the last graph point, the
    total and the state rows always agree.
  - The comparison with the prior year uses the same calendar date one year earlier.
  - Deceased bowlers still count in the totals, states and first season. Only the not-renewed list leaves them out.
  - The API accepts any year from 1900 to 2100 and answers an empty year with the "no data" shape. The page, not the
    API, limits staff to the years the list returns.
  - Bowler names are `[PersonalData]` (identifying, low risk).

## Phase 1: API

No schema change and no migration. A year holds about a thousand members, so the reader loads the rows for the years
it needs and counts in memory (as `Features/Series/MembersOnDateReader.cs` does). No new index.

Paths are under `src/`. Namespaces follow folders. Usings are left out where the names say enough.

### Endpoints

| Route | Returns | Used by |
| --- | --- | --- |
| `GET membership-years` | Years staff can pick, newest first | Year picker; "no data" wording |
| `GET membership-years/{year}/member-counts?excludeType=` | Total, change on last year, 14 months, states | Total, graph, table, states |
| `GET membership-years/{year}/non-renewals?page=&pageSize=` | Paged bowlers, most tournaments first | Top 5 and full list |
| `GET membership-years/{year}/first-season-counts` | New members, and how many bowled 2 or more | First season panel |

Null means "no data", never zero.

### Contracts (`Neba.Api.Contracts`)

`Security/Permission.cs`, new region beside the others:

```csharp
#region Memberships

/// <summary>Allows viewing the membership dashboard.</summary>
public static readonly Permissions ViewMemberships = new("Memberships.View", "View Memberships");

#endregion
```

`Memberships/MembershipYearBounds.cs` and `Memberships/MemberStateValues.cs`:

```csharp
public static class MembershipYearBounds
{
    public const int MinYear = 1900;
    public const int MaxYear = 2100;
}

/// <summary>The rows of "where members live".</summary>
public static class MemberStateValues
{
    public const string Other = "Other";
    public const string Unknown = "Unknown";

    public static readonly IReadOnlyCollection<string> NewEngland = ["CT", "ME", "MA", "NH", "RI", "VT"];
}
```

Responses. Give every property an XML `<summary>` and `<example>`, as `TaxReporting/ListYearlyEarnings` does.

```csharp
// Memberships/ListMembershipYears/MembershipYearResponse.cs
public sealed record MembershipYearResponse
{
    public required int Year { get; init; }
    public required bool IsCurrent { get; init; }
    /// <summary>Whether the year's season has statistics.</summary>
    public required bool HasSeasonStatistics { get; init; }
}

// Memberships/GetMemberCounts/MemberCountsResponse.cs (one type per file)
public sealed record MemberCountsResponse
{
    public required DateOnly AsOf { get; init; }
    public int? Total { get; init; }
    public int? PriorTotalAtSameDate { get; init; }
    public required IReadOnlyCollection<MemberMonthResponse> Months { get; init; }
    public required IReadOnlyCollection<MemberStateResponse> States { get; init; }
}

public sealed record MemberMonthResponse
{
    /// <summary>The last day of the chosen year's month.</summary>
    public required DateOnly MonthEnd { get; init; }
    public int? Count { get; init; }
    public int? PriorCount { get; init; }
}

public sealed record MemberStateResponse
{
    /// <summary>A New England state code, "Other" or "Unknown".</summary>
    public required string State { get; init; }
    public required int Count { get; init; }
}

// Memberships/ListNonRenewals/NonRenewalResponse.cs
public sealed record NonRenewalResponse
{
    public required string BowlerId { get; init; }

    [PersonalData]
    public required string BowlerName { get; init; }

    /// <summary>Tournaments bowled in the prior year's season.</summary>
    public required int Tournaments { get; init; }
}

// Memberships/GetFirstSeasonCounts/FirstSeasonCountsResponse.cs
public sealed record FirstSeasonCountsResponse
{
    public required int NewMembers { get; init; }
    public int? BowledTwoOrMore { get; init; }
}
```

`Memberships/IMembershipsApi.cs`:

```csharp
/// <summary>The membership dashboard API. Every method requires Memberships.View.</summary>
public interface IMembershipsApi
{
    [Get("/membership-years")]
    Task<IApiResponse<CollectionResponse<MembershipYearResponse>>> ListMembershipYearsAsync(
        CancellationToken cancellationToken = default);

    [Get("/membership-years/{year}/member-counts")]
    Task<IApiResponse<MemberCountsResponse>> GetMemberCountsAsync(
        int year,
        [Query(CollectionFormat.Multi)] IEnumerable<string>? excludeType = null,
        CancellationToken cancellationToken = default);

    [Get("/membership-years/{year}/non-renewals")]
    Task<IApiResponse<PaginationResponse<NonRenewalResponse>>> ListNonRenewalsAsync(
        int year, int page = 1, int pageSize = 25, CancellationToken cancellationToken = default);

    [Get("/membership-years/{year}/first-season-counts")]
    Task<IApiResponse<FirstSeasonCountsResponse>> GetFirstSeasonCountsAsync(
        int year, CancellationToken cancellationToken = default);
}
```

### Domain (`Neba.Api/Features/Memberships/Domain`)

In `MembershipRules.cs`, change `private const int YearlyRolloverMonth = 11;` to `internal const`.

`MembershipYear.cs`:

```csharp
/// <summary>A membership year: the calendar year a yearly membership ends in. Dates are Eastern.</summary>
internal static class MembershipYear
{
    private const int MonthsShown = 14;

    public static DateOnly Today(DateTimeOffset instant)
        => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, EasternTimeZone.Instance).DateTime);

    /// <summary>The newest year staff can pick: next year from 1 November.</summary>
    public static int LatestSelectable(DateOnly today)
        => today.Month >= MembershipRules.YearlyRolloverMonth ? today.Year + 1 : today.Year;

    /// <summary>Today, or 31 December of a year that has ended.</summary>
    public static DateOnly AsOf(int year, DateOnly today)
    {
        var yearEnd = new DateOnly(year, 12, 31);
        return today < yearEnd ? today : yearEnd;
    }

    /// <summary>The first day of each month shown: November of the year before through December.</summary>
    public static IReadOnlyList<DateOnly> MonthStarts(int year)
    {
        var first = new DateOnly(year - 1, MembershipRules.YearlyRolloverMonth, 1);
        return [.. Enumerable.Range(0, MonthsShown).Select(first.AddMonths)];
    }

    /// <summary>
    /// Members by the end of the month, or by <paramref name="today"/> in the current month.
    /// Null for a month that has not started.
    /// </summary>
    public static int? CountByMonth(IReadOnlyCollection<DateOnly> firstStarts, DateOnly monthStart, DateOnly today)
    {
        if (monthStart > today)
        {
            return null;
        }

        var monthEnd = monthStart.AddMonths(1).AddDays(-1);
        var cutoff = monthEnd < today ? monthEnd : today;

        return firstStarts.Count(start => start <= cutoff);
    }
}
```

`MembershipSeason.cs`:

```csharp
internal static class MembershipSeason
{
    /// <summary>The season that ends in the year; if none does, the one that covers it; else null.</summary>
    public static SeasonId? For(IReadOnlyCollection<(SeasonId Id, DateOnly StartDate, DateOnly EndDate)> seasons, int year)
    {
        var ordered = seasons.OrderByDescending(season => season.EndDate).ToArray();

        var match = ordered.Where(season => season.EndDate.Year == year)
            .Concat(ordered.Where(season => season.StartDate.Year <= year && year <= season.EndDate.Year))
            .Take(1)
            .ToArray();

        return match.Length == 0 ? null : match[0].Id;
    }
}
```

### Shared feature code (`Neba.Api/Features/Memberships`)

`MembershipYearReader.cs`. The two row records sit beside it.

```csharp
internal sealed record YearlyMembershipRow(BowlerId BowlerId, DateOnly StartDate, int Year);

internal sealed class MembershipYearReader(AppDbContext appDbContext)
{
    public static readonly IReadOnlyCollection<MembershipType> YearlyTypes =
        [.. MembershipType.List.Where(type => type.Kind == MembershipKind.Yearly)];

    /// <summary>Memberships of <paramref name="types"/> that end in a year from first through last.</summary>
    public async Task<IReadOnlyList<YearlyMembershipRow>> ReadAsync(
        IReadOnlyCollection<MembershipType> types, int firstYear, int lastYear, CancellationToken cancellationToken)
    {
        var from = new DateOnly(firstYear, 1, 1);
        var through = new DateOnly(lastYear, 12, 31);

        var rows = await appDbContext.Bowlers.AsNoTracking()
            .SelectMany(bowler => bowler.Memberships, (bowler, membership) => new
            {
                bowler.Id, membership.Type, membership.StartDate, membership.EndDate
            })
            .Where(row => row.EndDate >= from && row.EndDate <= through && types.Contains(row.Type))
            .ToListAsync(cancellationToken);

        return [.. rows.Select(row => new YearlyMembershipRow(row.Id, row.StartDate, row.EndDate.Year))];
    }

    public async Task<int?> ReadEarliestYearAsync(CancellationToken cancellationToken)
    {
        var earliest = await appDbContext.Bowlers.AsNoTracking()
            .SelectMany(bowler => bowler.Memberships)
            .Where(membership => YearlyTypes.Contains(membership.Type))
            .MinAsync(membership => (DateOnly?)membership.EndDate, cancellationToken);

        return earliest?.Year;
    }

    /// <summary>The years among <paramref name="years"/> whose season has statistics.</summary>
    public async Task<IReadOnlySet<int>> ReadYearsWithStatisticsAsync(
        IReadOnlyCollection<int> years, CancellationToken cancellationToken)
    {
        var seasons = await ReadSeasonsAsync(cancellationToken);
        var withStatistics = await appDbContext.BowlerSeasonStats.AsNoTracking()
            .Select(stats => stats.SeasonId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return years
            .Where(year => MembershipSeason.For(seasons, year) is { } id && withStatistics.Contains(id))
            .ToHashSet();
    }

    /// <summary>
    /// All tournaments each bowler bowled in the year's season (never the stats-eligible count).
    /// Null when the year has no season, or the season no statistics.
    /// </summary>
    public async Task<IReadOnlyDictionary<BowlerId, int>?> ReadTournamentCountsAsync(
        int year, CancellationToken cancellationToken)
    {
        var seasons = await ReadSeasonsAsync(cancellationToken);
        if (MembershipSeason.For(seasons, year) is not { } seasonId)
        {
            return null;
        }

        var counts = await appDbContext.BowlerSeasonStats.AsNoTracking()
            .Where(stats => stats.SeasonId == seasonId)
            .Select(stats => new { stats.BowlerId, stats.TotalTournaments })
            .ToDictionaryAsync(row => row.BowlerId, row => row.TotalTournaments, cancellationToken);

        return counts.Count == 0 ? null : counts;
    }

    private async Task<IReadOnlyCollection<(SeasonId Id, DateOnly StartDate, DateOnly EndDate)>> ReadSeasonsAsync(
        CancellationToken cancellationToken)
    {
        var seasons = await appDbContext.Seasons.AsNoTracking()
            .Select(season => new { season.Id, season.StartDate, season.EndDate })
            .ToListAsync(cancellationToken);

        return [.. seasons.Select(season => (season.Id, season.StartDate, season.EndDate))];
    }
}
```

`MembershipYearsEndpointGroup.cs`, `MembershipsFeatureConfiguration.cs`, `MembershipYearRequestRules.cs`:

```csharp
internal sealed class MembershipYearsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public MembershipYearsEndpointGroup()
    {
        VersionSets.CreateApi("Memberships", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("membership-years", endpoint => endpoint
            .Description(description => description
                .WithTags("Memberships")
                .ProducesProblemDetails(500)));
    }
}

internal static class MembershipsFeatureConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddMemberships()
        {
            services.AddScoped<MembershipYearReader>();

            return services;
        }
    }
}

internal static class MembershipYearRequestRules
{
    // TRequest, not T: see docs/learnings/backend.md (FeatureBoundaryTests).
    extension<TRequest>(IRuleBuilder<TRequest, int> rule)
    {
        public IRuleBuilderOptions<TRequest, int> IsMembershipYear(string codePrefix)
            => rule.InclusiveBetween(MembershipYearBounds.MinYear, MembershipYearBounds.MaxYear)
                .WithErrorCode($"{codePrefix}.YearInvalid")
                .WithMessage($"Year must be between {MembershipYearBounds.MinYear} and {MembershipYearBounds.MaxYear}.");
    }
}
```

Call `builder.Services.AddMemberships();` in `Neba.Api/InfrastructureConfiguration.cs` beside `AddTaxReporting()`.

### Endpoints: the shared shape

Every endpoint copies `Features/TaxReporting/ListYearlyEarnings/ListYearlyEarningsEndpoint.cs` (or
`ListTaxYearsEndpoint.cs` when there is no request):

```csharp
Group<MembershipYearsEndpointGroup>();
Options(options => options.WithVersionSet("Memberships").MapToApiVersion(new ApiVersion(1, 0)));
Policies(PermissionCatalog.ViewMemberships.PolicyName);
PreProcessor<NoStorePreProcessor<TRequest>>(); // EmptyRequest when there is none
Description(description => description
    .WithName("<name>")
    .WithTags("Admin")
    .Produces<TResponse>(StatusCodes.Status200OK)
    .ProducesProblemDetails(StatusCodes.Status400BadRequest) // only with a request
    .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
    .ProducesProblemDetails(StatusCodes.Status403Forbidden));
```

| Name | `Get(...)` | Request | Response |
| --- | --- | --- | --- |
| `ListMembershipYears` | `string.Empty` | none | `CollectionResponse<MembershipYearResponse>` |
| `GetMemberCounts` | `{year}/member-counts` | `GetMemberCountsRequest` | `MemberCountsResponse` |
| `ListNonRenewals` | `{year}/non-renewals` | `ListNonRenewalsRequest` | `PaginationResponse<NonRenewalResponse>` |
| `GetFirstSeasonCounts` | `{year}/first-season-counts` | `GetFirstSeasonCountsRequest` | `FirstSeasonCountsResponse` |

Each maps its DTO to its response field for field; `ListNonRenewals` sends `item.BowlerId.Value.ToString()` and
`item.Name.ToListName()`. Each has a `Summary<TEndpoint>` with a typed 200 example, 400 (if any), 401 and 403.

### Use cases

Queries are `internal sealed record`s implementing `IQuery<T>` with a "Not cached." summary. DTOs are
`internal sealed record`s with the response's properties (`NonRenewalDto` holds `BowlerId BowlerId`, `Name Name`,
`int Tournaments`). Handlers register by scanning.

`ListMembershipYears/`

```csharp
internal sealed record ListMembershipYearsQuery : IQuery<IReadOnlyCollection<MembershipYearDto>>;

internal sealed class ListMembershipYearsQueryHandler(MembershipYearReader reader, TimeProvider timeProvider)
    : IQueryHandler<ListMembershipYearsQuery, IReadOnlyCollection<MembershipYearDto>>
{
    public async Task<IReadOnlyCollection<MembershipYearDto>> HandleAsync(
        ListMembershipYearsQuery query, CancellationToken cancellationToken)
    {
        var today = MembershipYear.Today(timeProvider.GetUtcNow());
        var latest = MembershipYear.LatestSelectable(today);
        var earliest = Math.Min(await reader.ReadEarliestYearAsync(cancellationToken) ?? today.Year, today.Year);
        int[] years = [.. Enumerable.Range(earliest, latest - earliest + 1).Reverse()];
        var withStatistics = await reader.ReadYearsWithStatisticsAsync(years, cancellationToken);

        return [.. years.Select(year => new MembershipYearDto
        {
            Year = year,
            IsCurrent = year == today.Year,
            HasSeasonStatistics = withStatistics.Contains(year)
        })];
    }
}
```

`GetMemberCounts/`

```csharp
internal sealed class GetMemberCountsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    [BindFrom("excludeType")]
    public string[] ExcludeType { get; set; } = [];
}

// Validator rules
RuleFor(r => r.Year).IsMembershipYear("GetMemberCountsRequest");
RuleForEach(r => r.ExcludeType)
    .Must(code => MembershipYearReader.YearlyTypes.Any(type => type.Value == code))
    .WithErrorCode("GetMemberCountsRequest.ExcludeTypeInvalid")
    .WithMessage("Excluded types must be yearly membership types.");

internal sealed record GetMemberCountsQuery : IQuery<MemberCountsDto>
{
    public required int Year { get; init; }
    public required IReadOnlyCollection<string> ExcludedTypes { get; init; }
}

internal sealed class GetMemberCountsQueryHandler(
    MembershipYearReader reader, AppDbContext appDbContext, TimeProvider timeProvider)
    : IQueryHandler<GetMemberCountsQuery, MemberCountsDto>
{
    public async Task<MemberCountsDto> HandleAsync(GetMemberCountsQuery query, CancellationToken cancellationToken)
    {
        var today = MembershipYear.Today(timeProvider.GetUtcNow());
        var asOf = MembershipYear.AsOf(query.Year, today);
        var types = MembershipYearReader.YearlyTypes
            .Where(type => !query.ExcludedTypes.Contains(type.Value))
            .ToArray();

        var rows = await reader.ReadAsync(types, query.Year - 1, query.Year, cancellationToken);
        var current = FirstStarts(rows, query.Year);
        var prior = FirstStarts(rows, query.Year - 1);
        var members = current.Where(member => member.Value <= asOf).Select(member => member.Key).ToArray();

        return new MemberCountsDto
        {
            AsOf = asOf,
            Total = current.Count == 0 ? null : members.Length,
            PriorTotalAtSameDate = prior.Count == 0 ? null : prior.Values.Count(start => start <= asOf.AddYears(-1)),
            Months = [.. MembershipYear.MonthStarts(query.Year).Select(month => new MemberMonthDto
            {
                MonthEnd = month.AddMonths(1).AddDays(-1),
                Count = current.Count == 0 ? null : MembershipYear.CountByMonth(current.Values, month, today),
                PriorCount = prior.Count == 0 ? null : MembershipYear.CountByMonth(prior.Values, month.AddYears(-1), today)
            })],
            States = current.Count == 0 ? [] : await CountStatesAsync(members, cancellationToken)
        };
    }

    // Once per bowler per year, from the earliest start among the types shown.
    private static Dictionary<BowlerId, DateOnly> FirstStarts(IReadOnlyList<YearlyMembershipRow> rows, int year)
        => rows.Where(row => row.Year == year)
            .GroupBy(row => row.BowlerId)
            .ToDictionary(group => group.Key, group => group.Min(row => row.StartDate));

    private async Task<IReadOnlyCollection<MemberStateDto>> CountStatesAsync(
        BowlerId[] members, CancellationToken cancellationToken)
    {
        var addresses = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => members.Contains(bowler.Id))
            .Select(bowler => new { bowler.Address })
            .ToListAsync(cancellationToken);

        var counts = addresses
            .Select(row => StateOf(row.Address))
            .CountBy(state => state)
            .ToDictionary();

        return [.. MemberStateValues.NewEngland
            .OrderByDescending(state => counts.GetValueOrDefault(state))
            .ThenBy(state => state, StringComparer.Ordinal)
            .Append(MemberStateValues.Other)
            .Append(MemberStateValues.Unknown)
            .Select(state => new MemberStateDto { State = state, Count = counts.GetValueOrDefault(state) })];
    }

    private static string StateOf(Address? address)
        => address switch
        {
            null => MemberStateValues.Unknown,
            _ when address.Country == Country.UnitedStates && MemberStateValues.NewEngland.Contains(address.Region)
                => address.Region,
            _ => MemberStateValues.Other
        };
}
```

`ListNonRenewals/`

```csharp
internal sealed class ListNonRenewalsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    [BindFrom("page")]
    public int Page { get; set; } = 1;

    [BindFrom("pageSize")]
    public int PageSize { get; set; } = 25;
}

// Validator: IsMembershipYear("ListNonRenewalsRequest"), then the Page and PageSize rules and error codes
// of ListYearlyEarningsRequestValidator with the "ListNonRenewalsRequest" prefix.

internal sealed record ListNonRenewalsQuery : IQuery<PagedResult<NonRenewalDto>>, IPaginationQuery
{
    public required int Year { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
}

internal sealed class ListNonRenewalsQueryHandler(MembershipYearReader reader, AppDbContext appDbContext)
    : IQueryHandler<ListNonRenewalsQuery, PagedResult<NonRenewalDto>>
{
    private const int MinimumTournaments = 3;

    public async Task<PagedResult<NonRenewalDto>> HandleAsync(
        ListNonRenewalsQuery query, CancellationToken cancellationToken)
    {
        var tournaments = await reader.ReadTournamentCountsAsync(query.Year - 1, cancellationToken);
        if (tournaments is null)
        {
            return new PagedResult<NonRenewalDto>([], 0);
        }

        var rows = await reader.ReadAsync(
            MembershipYearReader.YearlyTypes, query.Year - 1, query.Year, cancellationToken);
        var renewed = rows.Where(row => row.Year == query.Year).Select(row => row.BowlerId).ToHashSet();

        var candidates = rows
            .Where(row => row.Year == query.Year - 1)
            .Select(row => row.BowlerId)
            .Distinct()
            .Where(id => !renewed.Contains(id) && tournaments.GetValueOrDefault(id) >= MinimumTournaments)
            .ToArray();

        var bowlers = await appDbContext.Bowlers.AsNoTracking()
            .Where(bowler => candidates.Contains(bowler.Id) && !bowler.IsDeceased)
            .Select(bowler => new { bowler.Id, bowler.Name })
            .ToListAsync(cancellationToken);

        var items = bowlers
            .OrderByDescending(bowler => tournaments[bowler.Id])
            .ThenBy(bowler => bowler.Name.LastName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(bowler => bowler.Name.FirstName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(bowler => bowler.Id.Value.ToString(), StringComparer.Ordinal)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(bowler => new NonRenewalDto
            {
                BowlerId = bowler.Id,
                Name = bowler.Name,
                Tournaments = tournaments[bowler.Id]
            });

        return new PagedResult<NonRenewalDto>([.. items], bowlers.Count);
    }
}
```

`GetFirstSeasonCounts/`

```csharp
// Request: [BindFrom("year")] int Year. Validator: IsMembershipYear("GetFirstSeasonCountsRequest").

internal sealed record GetFirstSeasonCountsQuery : IQuery<FirstSeasonCountsDto>
{
    public required int Year { get; init; }
}

internal sealed class GetFirstSeasonCountsQueryHandler(MembershipYearReader reader)
    : IQueryHandler<GetFirstSeasonCountsQuery, FirstSeasonCountsDto>
{
    private const int ReturnedAt = 2;

    public async Task<FirstSeasonCountsDto> HandleAsync(
        GetFirstSeasonCountsQuery query, CancellationToken cancellationToken)
    {
        var rows = await reader.ReadAsync([MembershipType.New], query.Year, query.Year, cancellationToken);
        var newMembers = rows.Select(row => row.BowlerId).Distinct().ToArray();
        var tournaments = await reader.ReadTournamentCountsAsync(query.Year, cancellationToken);

        return new FirstSeasonCountsDto
        {
            NewMembers = newMembers.Length,
            BowledTwoOrMore = tournaments is null
                ? null
                : newMembers.Count(id => tournaments.GetValueOrDefault(id) >= ReturnedAt)
        };
    }
}
```

### Security

In `Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs`, add `Permissions.ViewMemberships` to the
`[Roles.Webmaster]` and `[Roles.Manager]` arrays. Admin already gets every permission. No migration.

### Tests (`tests/Neba.Api.Tests`)

All use `[Component("Memberships")]` and follow the repo's test rules.

| File | Kind | Covers |
| --- | --- | --- |
| `Features/Memberships/Domain/MembershipYearTests.cs` | Unit | 31 October and 1 November; UTC just after midnight still the day before in Eastern; as-of for past, current and next year; 14 month starts; a month not started; the current month counts so far; starts before November in the first point |
| `Features/Memberships/Domain/MembershipSeasonTests.cs` | Unit | Ends in the year; only covers it (2020 in 2020-2021); both exist, ends wins; none |
| `Features/Memberships/GetMemberCounts/*HandlerTests.cs` | Integration | Once per bowler, earliest start among shown types; excluded types; all excluded gives nulls; temporary types never count; states add up to the total, with no address, a province and a non-New England state; prior total at the same date (and on 29 February); no prior year |
| `Features/Memberships/ListNonRenewals/*HandlerTests.cs` | Integration | 3 or more by `TotalTournaments` while `EligibleTournaments` is lower; renewed under any yearly type is out; deceased out; order; paging; no statistics |
| `Features/Memberships/GetFirstSeasonCounts/*HandlerTests.cs` | Integration | New type only; 2 or more; no statistics gives null; deceased still counted |
| `Features/Memberships/ListMembershipYears/*HandlerTests.cs` | Integration | Range; next year from 1 November; no memberships gives the current year; statistics flag |
| `Features/Memberships/*/*EndpointTests.cs` | Integration | Verify snapshot with its own seed each |
| `Features/Memberships/*/*ValidatorTests.cs` | Unit | Year bounds, `excludeType` (a temporary code fails), page, page size |
| `Features/Memberships/MembershipYearsAuthorizationTests.cs` | Integration | 401, 403, 200 and `no-store` for all four routes (model: `TaxYearsAuthorizationTests.cs`) |
| `Security/Infrastructure/SecurityRoleSeederTests.cs` | existing | Add the permission to the Webmaster and Manager arrays |

Factories in `tests/Neba.TestFactory/Memberships/`: one per new DTO and response (`Create` plus `Bogus`). The entity
factories (`BowlerMembershipFactory`, `BowlerFactory`, `BowlerSeasonStatsFactory`, `SeasonFactory`) exist; for
memberships with arbitrary dates use `bowler.AddLegacyMembership(...)`.

### Notes: not yet verified

- No code here has been compiled.
- Commits 5 and 6: check by integration test that EF Core translates `types.Contains(row.Type)` after the
  `SelectMany` projection (5 or 6), and materializes `new { bowler.Address }` for a bowler with no address (6).
- Season dates in the real database were not checked (see "Implementing this plan").

## Phase 2: UI

Website paths are under `src/Neba.Website.Server/`. Both pages are view-only, so no `DirtyFormGuard`. The layout is the
chosen mockup, `docs/plans/mockups/membership-dashboard/option-2.html`: the type checkboxes, graph and states share one
sheet (everything the filter changes), with Not renewed yet and First season outside it. The list page is
`not-renewed.html`. The mockups' "Dark preview" button, made-up numbers and SVG chart are not built.

### Mockups

- `docs/plans/mockups/membership-dashboard/option-2.html` (**chosen**), `not-renewed.html`.
- `option-1.html` and `option-3.html` were not chosen.

### Wiring

```csharp
// Management/ManagementModuleCatalog.cs
private static readonly IReadOnlyCollection<ManagementModule> Registered =
    [BowlerAddressesModule.Module, MembershipModule.Module, BowlingCentersModule.Module, TaxEarningsModule.Module, UsersModule.Module];

// Services/ApiServicesConfiguration.cs, beside the other RegisterApiEndpoint calls
services.RegisterApiEndpoint<IMembershipsApi>();
```

### `Management/Bowlers/Membership/MembershipModule.cs`

```csharp
internal static class MembershipModule
{
    public const string Route = "/management/membership";

    public const string NotRenewedRoute = Route + "/not-renewed";

    public const string Policy = "Permission:Memberships.View";

    public static readonly ManagementModule Module = new()
    {
        Name = "Membership",
        Group = ManagementGroups.Bowlers,
        Route = Route,
        Icon = "badge",
        Permission = Permissions.ViewMemberships,
    };

    /// <summary>The dashboard's address. A null year means the current one; no excluded types means all.</summary>
    public static string Href(int? year, IReadOnlyCollection<string>? excludedTypes = null)
    {
        List<string> query = [];

        if (year is { } value)
        {
            query.Add("year=" + value.ToString(CultureInfo.InvariantCulture));
        }

        query.AddRange((excludedTypes ?? []).Select(type => "excludeType=" + Uri.EscapeDataString(type)));

        return query.Count == 0 ? Route : Route + "?" + string.Join('&', query);
    }

    public static string NotRenewedHref(int year, int page = 1)
    {
        var href = NotRenewedRoute + "?year=" + year.ToString(CultureInfo.InvariantCulture);
        return page > 1 ? href + "&page=" + page.ToString(CultureInfo.InvariantCulture) : href;
    }
}
```

### `MembershipLoadState.cs` and `MembershipDisplay.cs`

All the page wording sits here, so bUnit and unit tests can check it.

```csharp
internal enum MembershipLoadState
{
    Loading,
    Loaded,
    Failed,
}

internal static class MembershipDisplay
{
    public static readonly IReadOnlyList<MembershipType> YearlyTypes =
        [.. MembershipType.List
            .Where(type => type.Kind == MembershipKind.Yearly)
            .OrderByDescending(type => type.Active)
            .ThenBy(type => type.LegacyId)];

    public static string Year(int year) => year.ToString(CultureInfo.InvariantCulture);

    public static string Number(int value) => value.ToString("N0", DisplayCulture.English);

    /// <summary>The words beside the total.</summary>
    public static string Standing(int year, int total, int? priorTotal)
    {
        var members = (total == 1 ? "member" : "members") + " in " + Year(year);

        return priorTotal switch
        {
            null => members + ". No " + Year(year - 1) + " memberships to compare.",
            { } prior when prior == total => members + ", the same as " + Year(year - 1) + " on the same date",
            { } prior => members + ", " + Number(Math.Abs(total - prior)) + (total > prior ? " ahead of " : " behind ")
                + Year(year - 1) + " on the same date"
        };
    }

    public static string NoMembers(int year, bool allTypesOff)
        => allTypesOff ? "No members to show. Turn on a membership type." : "No " + Year(year) + " memberships yet.";

    public static string NobodyToList(int year, MembershipYearResponse? priorYear)
        => priorYear switch
        {
            null => "There are no " + Year(year - 1) + " memberships to renew.",
            { HasSeasonStatistics: false } => "No tournament statistics for " + Year(year - 1) + ", so no one can be listed.",
            _ => "Everyone who bowled 3 or more tournaments in " + Year(year - 1) + " has renewed."
        };
}
```

### `MembershipYearPicker.razor` (+ `.razor.css`: `.year-picker { width: auto; min-width: 9rem; }`)

```razor
<select class="neba-select year-picker" aria-label="Membership year" disabled="@(Years is null)"
        @bind:get="MembershipDisplay.Year(Selected)" @bind:set="ChangeAsync">
    @foreach (var option in Years ?? [])
    {
        <option value="@MembershipDisplay.Year(option.Year)" selected="@(option.Year == Selected)">@Label(option)</option>
    }
</select>

@code {
    [Parameter, EditorRequired]
    public IReadOnlyCollection<MembershipYearResponse>? Years { get; set; }

    [Parameter, EditorRequired]
    public int Selected { get; set; }

    [Parameter, EditorRequired]
    public EventCallback<int> OnChange { get; set; }

    private static string Label(MembershipYearResponse option)
        => option.IsCurrent ? MembershipDisplay.Year(option.Year) + " (current)" : MembershipDisplay.Year(option.Year);

    private Task ChangeAsync(string value)
        => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var year) && year != Selected
            ? OnChange.InvokeAsync(year)
            : Task.CompletedTask;
}
```

### `MembershipTypeFilter.razor`

```razor
<fieldset class="types">
    <legend class="sr-only">Membership types counted</legend>
    @foreach (var type in MembershipDisplay.YearlyTypes)
    {
        <label>
            <input type="checkbox" checked="@(!Excluded.Contains(type.Value))"
                   @onchange="args => ToggleAsync(type.Value, args.Value is true)" />
            @type.Name
        </label>
    }
</fieldset>

@code {
    /// <summary>The codes of the types turned off.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyCollection<string> Excluded { get; set; } = [];

    [Parameter, EditorRequired]
    public EventCallback<IReadOnlyCollection<string>> OnChange { get; set; }

    private Task ToggleAsync(string code, bool isOn)
        => OnChange.InvokeAsync([.. MembershipDisplay.YearlyTypes
            .Select(type => type.Value)
            .Where(value => value == code ? !isOn : Excluded.Contains(value))]);
}
```

```css
.types { display: flex; flex-wrap: wrap; gap: 0.375rem 1.125rem; margin: 0 0 0.875rem; padding: 0; border: 0; }
.types label { display: inline-flex; gap: 0.375rem; align-items: center; font-size: 0.875rem; }
```

`sr-only` is already in `wwwroot/neba_theme.css`.

### `MembershipChart.razor`

No `@rendermode`: it is a child of an interactive page.

```razor
@using ApexCharts
@using Neba.Api.Contracts.Memberships.GetMemberCounts

<div class="member-chart">
    <ApexChart @key="Months" TItem="MemberMonthResponse" Options="_options">
        <ApexPointSeries TItem="MemberMonthResponse" Items="_items" Name="@MembershipDisplay.Year(Year)"
                         SeriesType="SeriesType.Line" XValue="month => AxisLabel(month.MonthEnd)"
                         YValue="month => (decimal?)month.Count" Color="#3E4FD9" />
        <ApexPointSeries TItem="MemberMonthResponse" Items="_items" Name="@MembershipDisplay.Year(Year - 1)"
                         SeriesType="SeriesType.Line" XValue="month => AxisLabel(month.MonthEnd)"
                         YValue="month => (decimal?)month.PriorCount" Color="#B98C2D" />
    </ApexChart>

    <details>
        <summary>Show as table</summary>
        <table class="neba-table">
            <thead>
                <tr>
                    <th scope="col">End of month</th>
                    <th scope="col" class="num">@MembershipDisplay.Year(Year)</th>
                    <th scope="col" class="num">@MembershipDisplay.Year(Year - 1)</th>
                </tr>
            </thead>
            <tbody>
                @foreach (var month in _items)
                {
                    <tr>
                        <td>@month.MonthEnd.ToString("MMMM yyyy", DisplayCulture.English)</td>
                        <td class="num">@Cell(month.Count, month.MonthEnd)</td>
                        <td class="num">@Cell(month.PriorCount, month.MonthEnd.AddYears(-1))</td>
                    </tr>
                }
            </tbody>
        </table>
    </details>
</div>

@code {
    private List<MemberMonthResponse> _items = [];
    private ApexChartOptions<MemberMonthResponse> _options = new();

    [Parameter, EditorRequired]
    public int Year { get; set; }

    [Parameter, EditorRequired]
    public IReadOnlyCollection<MemberMonthResponse> Months { get; set; } = [];

    [Parameter, EditorRequired]
    public DateOnly AsOf { get; set; }

    protected override void OnParametersSet()
    {
        _items = [.. Months];
        _options = new ApexChartOptions<MemberMonthResponse>
        {
            Chart = new Chart { Height = 270, Toolbar = new Toolbar { Show = false }, Zoom = new Zoom { Enabled = false } },
            // Prior year dashed and without markers, so the lines differ without color.
            Stroke = new Stroke { Curve = Curve.Straight, Width = new List<double> { 3, 2.5 }, DashArray = new List<double> { 0, 7 } },
            Markers = new Markers { Size = new List<double> { 4, 0 } },
            Legend = new Legend { Show = true, Position = LegendPosition.Bottom, HorizontalAlign = Align.Left },
        };
    }

    // A month not started has no count; a past month with none has no memberships to compare.
    private string Cell(int? count, DateOnly monthEnd)
    {
        if (count is { } value)
        {
            return MembershipDisplay.Number(value);
        }

        return new DateOnly(monthEnd.Year, monthEnd.Month, 1) > AsOf ? "Not yet" : "No data";
    }

    private static string AxisLabel(DateOnly monthEnd)
        => monthEnd.ToString("MMM ’yy", DisplayCulture.English);
}
```

Note: `AsOf` is today for the current and next year; for a past year it is 31 December, and every month shown has
started, so "Not yet" never appears there.

`MembershipChart.razor.css`. Colors come from theme tokens and local variables, so `.dark` works:

```css
.member-chart { --member-this: var(--neba-blue-700); --member-prior: #b98c2d; }
.dark .member-chart { --member-this: #8fa2ff; --member-prior: #e0b458; }
.member-chart ::deep .apexcharts-series[rel='1'] path { stroke: var(--member-this); }
.member-chart ::deep .apexcharts-series[rel='2'] path { stroke: var(--member-prior); }
.member-chart ::deep .apexcharts-series[rel='1'] .apexcharts-marker { fill: var(--member-this); }
.member-chart ::deep .apexcharts-text,
.member-chart ::deep .apexcharts-legend-text { fill: var(--neba-text-muted); color: var(--neba-text-muted) !important; }
.member-chart ::deep .apexcharts-gridline { stroke: var(--neba-border); }
.member-chart summary { cursor: pointer; font-size: 0.875rem; color: var(--neba-blue-700); }
.dark .member-chart summary { color: var(--member-this); }
.num { text-align: right; font-variant-numeric: tabular-nums; }
```

Check the `::deep` selectors, the legend swatches and the tooltip in a real browser in both themes; ApexCharts'
class names were not verified.

### `MemberStates.razor`

```razor
@using System.Globalization
@using Neba.Api.Contracts.Memberships.GetMemberCounts

<h2>Where members live</h2>
@if (States.Count == 0)
{
    <p class="mgmt-muted">No members to show.</p>
}
else
{
    <ul>
        @foreach (var row in States)
        {
            <li>
                <span>@row.State</span>
                <span aria-hidden="true"><i style="width: @Width(row.Count)"></i></span>
                <b>@MembershipDisplay.Number(row.Count)</b>
            </li>
        }
    </ul>
}

@code {
    [Parameter, EditorRequired]
    public IReadOnlyCollection<MemberStateResponse> States { get; set; } = [];

    private string Width(int count)
    {
        var top = Math.Max(States.Max(row => row.Count), 1);
        return (count * 100d / top).ToString("0.##", CultureInfo.InvariantCulture) + "%";
    }
}
```

```css
h2 { margin: 0 0 0.5rem; font-size: 1.0625rem; }
ul { margin: 0; padding: 0; list-style: none; }
li { display: grid; grid-template-columns: 4.5rem 1fr 3rem; gap: 0.5rem; align-items: center; padding: 0.25rem 0; font-size: 0.875rem; }
i { display: block; height: 0.875rem; background: var(--neba-blue-700); border-radius: 0 4px 4px 0; }
.dark i { background: #8fa2ff; }
b { text-align: right; font-variant-numeric: tabular-nums; }
```

### `MembershipDashboard.razor`

```razor
@page "/management/membership"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management.Bowlers.Membership
@attribute [Authorize(Policy = MembershipModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Membership - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Membership" HelpDocName="membership-dashboard">
    <Actions>
        @if (_year is { } picked)
        {
            <MembershipYearPicker Years="@_years" Selected="@picked" OnChange="ChangeYear" />
        }
    </Actions>
</ManagementPageHeader>

@if (_unknownYear is { } missing)
{
    <div class="mgmt-sheet mgmt-state" role="status">
        <p>There is no membership year @MembershipDisplay.Year(missing).</p>
        <a class="neba-btn neba-btn-secondary" href="@MembershipModule.Href(null)">Go to the current year</a>
    </div>
}
else if (_year is not { } year)
{
    @if (_yearsState == MembershipLoadState.Failed)
    {
        <div class="mgmt-sheet mgmt-state" role="alert">
            <p>The membership years could not be loaded.</p>
            <button type="button" class="neba-btn neba-btn-secondary" @onclick="LoadForAddressAsync">Try again</button>
        </div>
    }
    else
    {
        <DelayedSkeleton IsLoading="@true" Label="Loading membership">
            <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
            <ChildContent></ChildContent>
        </DelayedSkeleton>
    }
}
else
{
    <section class="mgmt-sheet mgmt-pad" aria-label="Members" aria-busy="@(_countsState == MembershipLoadState.Loading ? "true" : "false")">
        <MembershipTypeFilter Excluded="@_excluded" OnChange="ChangeTypes" />

        @if (_countsState == MembershipLoadState.Failed)
        {
            <div class="mgmt-state" role="alert">
                <p>The member counts could not be loaded.</p>
                <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadCountsAsync">Try again</button>
            </div>
        }
        else if (_counts is null)
        {
            <DelayedSkeleton IsLoading="@true" Label="Loading member counts">
                <Skeleton><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></Skeleton>
                <ChildContent></ChildContent>
            </DelayedSkeleton>
        }
        else if (_counts.Total is not { } total)
        {
            <div class="mgmt-state"><p>@MembershipDisplay.NoMembers(year, AllTypesOff)</p></div>
        }
        else
        {
            <div class="filtered">
                <div>
                    <p class="figure" role="status">
                        <b>@MembershipDisplay.Number(total)</b>
                        <span>@MembershipDisplay.Standing(year, total, _counts.PriorTotalAtSameDate)</span>
                    </p>
                    <MembershipChart Year="@year" Months="@_counts.Months" AsOf="@_counts.AsOf" />
                </div>
                <div class="states"><MemberStates States="@_counts.States" /></div>
            </div>
        }
    </section>

    <div class="panels">
        <section class="mgmt-sheet mgmt-pad" aria-labelledby="not-renewed-heading">
            <h2 id="not-renewed-heading">Not renewed yet</h2>
            <p class="mgmt-muted mgmt-small">Members in @MembershipDisplay.Year(year - 1) who bowled 3 or more tournaments</p>

            @if (_lapsedState == MembershipLoadState.Failed)
            {
                <div class="mgmt-state" role="alert">
                    <p>This list could not be loaded.</p>
                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadLapsedAsync">Try again</button>
                </div>
            }
            else if (_lapsed is null)
            {
                <p class="mgmt-muted">Loading…</p>
            }
            else if (_lapsed.TotalItems == 0)
            {
                <p>@MembershipDisplay.NobodyToList(year, PriorYear)</p>
            }
            else
            {
                <ul class="lapsed">
                    @foreach (var bowler in _lapsed.Items)
                    {
                        <li @key="bowler.BowlerId">
                            <span>@bowler.BowlerName</span>
                            <span class="mgmt-muted">@("tournament".ToQuantity(bowler.Tournaments))</span>
                        </li>
                    }
                </ul>
                <a class="neba-text-link" href="@MembershipModule.NotRenewedHref(year)">All @MembershipDisplay.Number(_lapsed.TotalItems) not renewed</a>
            }
        </section>

        <section class="mgmt-sheet mgmt-pad" aria-labelledby="first-season-heading">
            <h2 id="first-season-heading">First season</h2>

            @if (_firstState == MembershipLoadState.Failed)
            {
                <div class="mgmt-state" role="alert">
                    <p>These counts could not be loaded.</p>
                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadFirstSeasonAsync">Try again</button>
                </div>
            }
            else if (_first is null)
            {
                <p class="mgmt-muted">Loading…</p>
            }
            else if (_first.NewMembers == 0)
            {
                <p>No new members in @MembershipDisplay.Year(year) yet.</p>
            }
            else
            {
                <p class="big">@MembershipDisplay.Number(_first.NewMembers)</p>
                <p class="mgmt-muted">new @(_first.NewMembers == 1 ? "member" : "members") in @MembershipDisplay.Year(year).</p>
                @if (_first.BowledTwoOrMore is { } returned)
                {
                    <p>@MembershipDisplay.Number(returned) @(returned == 1 ? "has" : "have") bowled 2 or more tournaments.</p>
                }
                else
                {
                    <p>No @MembershipDisplay.Year(year) tournament statistics yet.</p>
                }
            }
        </section>
    </div>
}
```

### `MembershipDashboard.razor.cs`

`Restart`, `Cancel`, `ShowChanges` and `IsStill` are copied from `YearlyEarnings.razor.cs`.

```csharp
public sealed partial class MembershipDashboard : ComponentBase, IDisposable
{
    private const string ApiName = "Memberships";
    private const int TopNotRenewed = 5;

    private CancellationTokenSource? _yearsWork;
    private CancellationTokenSource? _countsWork;
    private CancellationTokenSource? _lapsedWork;
    private CancellationTokenSource? _firstWork;
    private bool _isDisposed;

    private int? _year;
    private int? _unknownYear;
    private IReadOnlyCollection<string> _excluded = [];
    private (int Year, string Excluded)? _countsLoadedFor;
    private int? _panelsLoadedFor;

    private IReadOnlyCollection<MembershipYearResponse>? _years;
    private MembershipLoadState _yearsState = MembershipLoadState.Loading;
    private MemberCountsResponse? _counts;
    private MembershipLoadState _countsState = MembershipLoadState.Loading;
    private PaginationResponse<NonRenewalResponse>? _lapsed;
    private MembershipLoadState _lapsedState = MembershipLoadState.Loading;
    private FirstSeasonCountsResponse? _first;
    private MembershipLoadState _firstState = MembershipLoadState.Loading;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IMembershipsApi MembershipsApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "year")]
    public int? Year { get; set; }

    [SupplyParameterFromQuery(Name = "excludeType")]
    public string[]? ExcludeType { get; set; }

    private bool AllTypesOff => _excluded.Count == MembershipDisplay.YearlyTypes.Count;

    private MembershipYearResponse? PriorYear => _years?.FirstOrDefault(entry => entry.Year == _year - 1);

    protected override Task OnParametersSetAsync()
        // On the way to another portal page, this one still hears the new address.
        => IsAtThisPage() ? LoadForAddressAsync() : Task.CompletedTask;

    private bool IsAtThisPage()
        => string.Equals(
            Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, MembershipModule.Route, StringComparison.OrdinalIgnoreCase);

    private async Task LoadForAddressAsync()
    {
        // Anything that is not a yearly type's code is dropped.
        _excluded = [.. MembershipDisplay.YearlyTypes
            .Select(type => type.Value)
            .Where(code => ExcludeType?.Contains(code, StringComparer.Ordinal) == true)];

        if (_years is null)
        {
            var address = Navigation.Uri;
            await LoadYearsAsync();

            if (_years is null || !IsStill(address))
            {
                return;
            }
        }

        var year = Year ?? _years.FirstOrDefault(entry => entry.IsCurrent)?.Year;
        _unknownYear = year is { } asked && _years.All(entry => entry.Year != asked) ? asked : null;

        if (year is null || _unknownYear is not null)
        {
            _year = null;
            _countsLoadedFor = null;
            _panelsLoadedFor = null;
            return;
        }

        _year = year;
        List<Task> work = [];
        var countsKey = (year.Value, string.Join(',', _excluded));

        if (_countsLoadedFor != countsKey)
        {
            _countsLoadedFor = countsKey;
            work.Add(LoadCountsAsync());
        }

        if (_panelsLoadedFor != year)
        {
            _panelsLoadedFor = year;
            work.Add(LoadLapsedAsync());
            work.Add(LoadFirstSeasonAsync());
        }

        await Task.WhenAll(work);
    }

    private void ChangeYear(int year) => Navigation.NavigateTo(MembershipModule.Href(year, _excluded));

    private void ChangeTypes(IReadOnlyCollection<string> excluded)
        => Navigation.NavigateTo(MembershipModule.Href(_year, excluded));

    private async Task LoadYearsAsync()
    {
        var token = Restart(ref _yearsWork);
        _yearsState = MembershipLoadState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "ListMembershipYears", MembershipsApi.ListMembershipYearsAsync, token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _years = result.IsError ? null : [.. result.Value.Items];
        _yearsState = result.IsError ? MembershipLoadState.Failed : MembershipLoadState.Loaded;
        ShowChanges();
    }

    private async Task LoadCountsAsync()
    {
        if (_year is not { } year)
        {
            return;
        }

        var token = Restart(ref _countsWork);
        var excluded = _excluded;
        _counts = null;
        _countsState = MembershipLoadState.Loading;

        var result = await Executor.ExecuteAsync(
            ApiName, "GetMemberCounts", ct => MembershipsApi.GetMemberCountsAsync(year, excluded, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        _counts = result.IsError ? null : result.Value;
        _countsState = result.IsError ? MembershipLoadState.Failed : MembershipLoadState.Loaded;
        ShowChanges();
    }

    // LoadLapsedAsync and LoadFirstSeasonAsync have the same shape as LoadCountsAsync:
    //   "ListNonRenewals"      => MembershipsApi.ListNonRenewalsAsync(year, 1, TopNotRenewed, ct)
    //   "GetFirstSeasonCounts" => MembershipsApi.GetFirstSeasonCountsAsync(year, ct)

    public void Dispose()
    {
        _isDisposed = true;
        Cancel(ref _yearsWork);
        Cancel(ref _countsWork);
        Cancel(ref _lapsedWork);
        Cancel(ref _firstWork);
    }
}
```

For an unknown year, cancel the counts, not-renewed and first-season loads before returning.

### `MembershipDashboard.razor.css`

```css
.filtered { display: grid; grid-template-columns: minmax(0, 2.2fr) minmax(0, 1fr); gap: 1.5rem; }
.states { padding-left: 1.375rem; border-left: 1px solid var(--neba-border); }
.figure { display: flex; flex-wrap: wrap; gap: 0.25rem 0.75rem; align-items: baseline; margin: 0 0 0.5rem; }
.figure b { font: 800 2.125rem/1.1 var(--neba-font-display); font-variant-numeric: tabular-nums; }
.panels { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-top: 1rem; }
h2 { margin: 0; font-size: 1.0625rem; }
.lapsed { margin: 0.5rem 0; padding: 0; list-style: none; }
.lapsed li { display: flex; justify-content: space-between; gap: 0.75rem; padding: 0.4375rem 0; border-bottom: 1px solid var(--neba-border); }
.big { margin: 0.5rem 0 0.25rem; font: 800 2.5rem/1.1 var(--neba-font-display); font-variant-numeric: tabular-nums; }

@media (max-width: 900px) {
    .filtered, .panels { grid-template-columns: 1fr; }
    .states { padding: 0.875rem 0 0; border-left: 0; border-top: 1px solid var(--neba-border); }
}
```

### `NotRenewedList.razor` and `.razor.cs`

```razor
@page "/management/membership/not-renewed"
@using Microsoft.AspNetCore.Authorization
@using Neba.Website.Server.Management.Bowlers.Membership
@attribute [Authorize(Policy = MembershipModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Not Renewed - BowlNEBA</PageTitle>

<ManagementPageHeader Title="@Heading" Description="@Subheading" HelpDocName="membership-dashboard" />

<p><a class="neba-text-link" href="@MembershipModule.Href(_year)">Back to Membership</a></p>

<section class="mgmt-sheet" aria-label="Not renewed">
    @if (_state == MembershipLoadState.Failed)
    {
        <div class="mgmt-state" role="alert">
            <p>This list could not be loaded.</p>
            <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadForAddressAsync">Try again</button>
        </div>
    }
    else if (_unknownYear is { } missing)
    {
        <div class="mgmt-state" role="status"><p>There is no membership year @MembershipDisplay.Year(missing).</p></div>
    }
    else if (_list is null || _year is not { } year)
    {
        <DelayedSkeleton IsLoading="@true" Label="Loading the list">
            <Skeleton><div class="mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
            <ChildContent></ChildContent>
        </DelayedSkeleton>
    }
    else if (_list.TotalItems == 0)
    {
        <div class="mgmt-state"><p>@MembershipDisplay.NobodyToList(year, PriorYear)</p></div>
    }
    else
    {
        <table class="neba-table">
            <thead>
                <tr>
                    <th scope="col">Bowler</th>
                    <th scope="col" class="num">Tournaments in @MembershipDisplay.Year(year - 1)</th>
                </tr>
            </thead>
            <tbody>
                @foreach (var bowler in _list.Items)
                {
                    <tr @key="bowler.BowlerId">
                        <td>@bowler.BowlerName</td>
                        <td class="num">@MembershipDisplay.Number(bowler.Tournaments)</td>
                    </tr>
                }
            </tbody>
        </table>
        <div class="mgmt-pad">
            <ManagementPager PageNumber="@_list.PageNumber" PageSize="@_list.PageSize" TotalItems="@_list.TotalItems"
                             PageHref="PageHref" AriaLabel="Not renewed pages" />
        </div>
    }
</section>
```

Code-behind (CSS: `.num { text-align: right; font-variant-numeric: tabular-nums; }`):

- Query parameters `year` and `page`; page size 25.
- `Heading`: "Not renewed yet, {year}" ("Not renewed yet" until the year is known). `Subheading`: "Members in
  {year - 1} who bowled 3 or more tournaments".
- Same path check against `MembershipModule.NotRenewedRoute`, same year resolution as the dashboard, then
  `ListNonRenewalsAsync(year, page, 25, ct)`.
- A page past the last navigates to the last with `replace: true`, only while still at this page (as
  `YearlyEarnings.LoadListAsync`).
- `PageHref(page) => MembershipModule.NotRenewedHref(_year!.Value, page)`.

### Docs

- `docs/help/membership-dashboard.md` (embedded automatically): who can open it, how a membership year works, what each
  panel counts, what the checkboxes change and do not change, and that tournament counts are as fresh as the last
  statistics update from the Software. Screenshots by a new
  `tests/e2e/docs-screenshots/membership-dashboard.spec.ts`.
- `docs/policies/README.md`: a row for `Memberships.View`, beside the Tax row.
- `docs/design/management-portal/README.md`: delete the **Membership** row under "Ideas for later".
- `docs/ubiquitous-language.md`: **Membership year** (the calendar year a yearly membership ends in), **Not renewed**
  (member last year, none this year, 3 or more tournaments last season), **First season** (holds a New Member
  membership for the year).

### Tests

bUnit, `tests/Neba.Website.Tests/Management/Bowlers/Membership/`, `[Component("Memberships")]`, `StubApiResponse<T>`,
strict mocks, `JSInterop.Mode = Loose` where the chart renders (as `Stats/PointsRaceChartTests.cs`):

| File | Covers |
| --- | --- |
| `MembershipModuleTests.cs` | Addresses with and without year, types and page |
| `MembershipDisplayTests.cs` | Ahead, behind, same, no prior, one member; each empty-list sentence |
| `MembershipDashboardTests.cs` | Current year by default; a type change reloads counts only; a year change reloads all; unknown year; each failed panel and retry; no-data wording; top 5 and "All N" link |
| `MembershipTypeFilterTests.cs` | Six boxes, ticked by default; unticking reports the codes |
| `MembershipChartTests.cs` | Table rows match the response; "Not yet" against "No data" |
| `MemberStatesTests.cs` | Rows, bar widths, empty |
| `NotRenewedListTests.cs` | Rows, pager links, past-the-last-page redirect, empty wording |

Existing: `ManagementModuleCatalogTests` (add Membership after Bowler Addresses), `ManagementPortalPolicyTests` (add
`Memberships.View`), and a client registration test beside `Services/ApiServicesTaxReportingClientTests.cs`.

E2E:

- `tests/e2e/mock-api/mock-memberships.ts`: `resolveMembershipGetRoute(pathname, params)` answering the four routes with
  fixed data (current year, one earlier year, 47 not renewed so paging works; counts that shrink when `excludeType` is
  sent). Export the constants the spec asserts. In `mock-api-server.ts`, import it, `export * from './mock-memberships'`
  and add it to the resolver chain beside `resolveTaxReportingGetRoute`.
- `mock-api-server.ts`: add `Memberships.View` to `ALL_PERMISSION_VALUES` and to the Manager and Webmaster entries of
  `MOCK_ROLES`.
- `tests/e2e/MembershipDashboard.spec.ts` (model `TaxEarnings.spec.ts`; sign in with
  `/__test/login?permissions=Memberships.View`): opens on the current year; refused without the permission; unticking a
  type changes the address and total; "All N" reaches the list and page 2 works; no sideways scroll at phone width.
- `tests/e2e/ManagementPortal.spec.ts`: menu link order.

### Notes: checked in commit 10

The chart option types, `::deep` selectors, the gap for a null `YValue` and the `string[]` query binding work. Changes from
the drafts: the phone column is `minmax(0, 1fr)`, the CSS also colors the legend and tooltip dots and the dark tooltip,
and `ExcludeType` suppresses CA1819. The notes below are the originals.

- No code here has been compiled. Commit 10 surfaces most of the following.
- Chart: the option property types (`Width`, `DashArray`, `Size` from lists), the `::deep` selectors and that a null
  `YValue` leaves a gap were not run. Blazor-ApexCharts is 8.0.0.
- Whether `[SupplyParameterFromQuery]` re-supplies `string[]` as expected after `NavigateTo` (commit 10).

## The `/create-pull-request` skill

1. `git mv .claude/skills/create-pr .claude/skills/create-pull-request`.
2. In its `SKILL.md`: `name: create-pull-request`; in `description`, usage becomes
   `/create-pull-request [base-branch] [milestone]` and add "then checks the branch's issue is linked"; change both
   `/create-pr` mentions in the steps.
3. Update `AGENTS.md` (the skills table row "Prepare, describe and open a PR") and the `description` of
   `.claude/skills/pull-request-prep/SKILL.md` ("Not for opening the PR (create-pull-request)").
4. Insert this step between "Create the PR" and "Clean up and reply", and renumber:

````markdown
### 8. Check the issue link

If the branch name starts with digits and a hyphen (`304-feature-...`), those digits are the issue number. Skip this
step otherwise. After the PR exists, run:

```
gh pr view <number> --json closingIssuesReferences --jq '.closingIssuesReferences[].number'
```

If the output has the issue number, GitHub has linked it (it does this for a branch created from the issue). If not,
warn the owner that the PR is not linked to issue #<n> and ask them to link it under the PR's Development section.
Do not comment on the issue, edit the PR body or add `Closes #<n>`.
````

5. In the last step, add "whether the issue is linked" to what the reply reports.

## Commit plan

Commit in this order. Each one builds and passes its own tests. Stage files by name.

1. **Add the membership dashboard plan**
   Files: `docs/plans/membership-dashboard.md`, `docs/plans/mockups/membership-dashboard/`.
   Why: the design the rest of the branch builds from.
2. **Rename create-pr to create-pull-request and check the issue link**
   Files: `.claude/skills/create-pull-request/SKILL.md`, `AGENTS.md`, `.claude/skills/pull-request-prep/SKILL.md`.
   Why: match `pull-request-prep`, and catch PRs that miss their issue.
3. **Add the Memberships.View permission**
   Files: `Permission.cs`, `SecurityRoleSeeder.cs`, `SecurityRoleSeederTests.cs`, `docs/policies/README.md`,
   `tests/e2e/mock-api/mock-api-server.ts` (permission values and mock roles).
   Why: everything after it names this permission.
4. **Add the membership year and season rules**
   Files: `MembershipYear.cs`, `MembershipSeason.cs`, `MembershipRules.cs`, their tests,
   `docs/ubiquitous-language.md`.
   Why: the date rules, testable without a database.
5. **List the membership years**
   Files: `MembershipYearReader.cs` (with its row record), `MembershipYearsEndpointGroup.cs`,
   `MembershipsFeatureConfiguration.cs`, `InfrastructureConfiguration.cs`, `ListMembershipYears/`,
   `IMembershipsApi.cs` and the response, factories, tests, the first authorization test.
   Why: the API decides which years exist and which is current.
6. **Count members by month and state**
   Files: `GetMemberCounts/`, `MembershipYearBounds.cs`, `MemberStateValues.cs`, `MembershipYearRequestRules.cs`,
   contracts, factories, tests.
   Why: the total, graph and states come from one filtered set, so they always agree.
7. **List members who have not renewed**
   Files: `ListNonRenewals/`, contracts, factories, tests.
8. **Count first season members**
   Files: `GetFirstSeasonCounts/`, contracts, factories, tests.
9. **Add membership routes to the e2e mock**
   Files: `tests/e2e/mock-api/mock-memberships.ts`, `mock-api-server.ts`.
   Why: the pages need answers before their specs run.
10. **Add the Membership dashboard with total, graph and states**
    Files: `MembershipModule.cs`, `MembershipLoadState.cs`, `MembershipDisplay.cs`, `MembershipYearPicker.razor`,
    `MembershipTypeFilter.razor`, `MembershipChart.razor`, `MemberStates.razor`, `MembershipDashboard.razor` and its
    code and styles (without the two lower panels), `ManagementModuleCatalog.cs`, `ApiServicesConfiguration.cs`,
    `docs/help/membership-dashboard.md`, bUnit tests, catalog and policy tests, `MembershipDashboard.spec.ts`,
    `ManagementPortal.spec.ts`.
    The lapsed and first-season fields, loads and markup wait for commit 11.
    Why: a working page the help button and sidebar can point to.
11. **Show who has not renewed and the first season counts**
    Files: the two dashboard panels, `NotRenewedList.razor` and its code and styles, bUnit tests, more cases in
    `MembershipDashboard.spec.ts`, the help doc.
12. **Document the Membership dashboard**
    Files: help screenshots and `tests/e2e/docs-screenshots/membership-dashboard.spec.ts`,
    `docs/design/management-portal/README.md`.
    Why: screenshots need the finished page, and the idea is no longer "for later".
