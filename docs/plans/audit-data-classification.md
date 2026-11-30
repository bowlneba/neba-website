# Audit records apply data classification everywhere (issue #292, v1.4.1)

Fix database (EF) audit records so that private values never appear and personal values appear masked, for create, update and delete, in both the application and security data. A test must fail when a new audited entity or field has not been reviewed.

## Decisions locked in during scoping

All dated 2026-11-30.

**Source and release**

- Issue [#292](https://github.com/bowlneba/neba-website/issues/292) and its tech lead comment.
- Branch `292-bug-audit-records-must-apply-data-classification-to-changed-values`. It ships as **v1.4.1** through a normal PR to `main` and the normal deploy, not `hotfix.yml`.
- No migration.
- The "Update .gitignore" commit already on the branch stays in the same PR.

**What is wrong today** (checked with a throwaway probe against Audit.NET 33.0.0)

- `AuditEnrichmentAction` replaces only `ColumnValues`. `Changes` (old and new values on update) and `PrimaryKey` stay raw. `ErrorMessage` holds the full exception text.
- `ApplicationUser.NormalizedEmail` and `NormalizedUserName` have no classification, so even a create writes the email in clear.
- The app saves each event twice (`InsertOnStartReplaceOnEnd`). The action clears `entry.Entity` on the first write, so the second write is not scrubbed, and Audit.NET has by then put database-generated values back.
- `AuditPayloadScrubber` masks personal values only when they are strings.
- No domain entity carries a classification.

**Facts the design rests on** (from the same probe)

- `EventEntry.GetEntry().Metadata` gives the EF entity type on both writes, after delete and after a failed save, with `IncludeEntityObjects(false)`.
- `UseOptIn().Include<T>()` matches shared-type owned entities by CLR type.
- An owned type has its own audit entry only when opted in, including nested owned types that share the owner's table.
- A property override keeps its own `PropertyInfo`, so an attribute on the override is visible.

**Rules**

- Scope: EF audit entries. The masking fix in the shared scrubber also covers API request bodies. API and Hangfire audit are otherwise unchanged.
- When in doubt, drop the value: a column that matches no property, or an entry that fails to scrub, keeps its column names and loses its values.
- A classification on an owned or complex property covers every column under it.
- Private wins over personal.
- Every write of an event is scrubbed.
- A failed save records exception type names, the PostgreSQL error code and the constraint name, never message text.
- Encrypted values and their hashes are private.
- The audit scrubber caches classification per entity type, is thread-safe and adds no database call. A problem with auditing never fails the save.
- Classify people's data only. Personal: bowler date of birth; sponsor contact name, phone and email. Security: also `NormalizedEmail` and `NormalizedUserName`. Bowler names and business contact details stay public.
- `SponsorContactInput` is marked too, so the API request audit does not record in clear what the EF audit masks.
- Supersedes the current record shape: `ColumnValues` is keyed by column name (snake case, in both contexts) instead of being a property-keyed projection of the entity object, and a private column is listed with `[redacted]` instead of left out. No code reads these records.
- Opt in the owned types of audited entities (`PhoneNumber`, `ContactInfo`, `EmailAddress`, `LaneConfiguration`, `LaneRange`, `ArticleAttachment`, `SeriesFinale`). A change to one of them alone now writes its own record; today it writes none.
- Supersedes the old mask: a one-character personal value becomes `*` instead of showing in clear.
- Guard test: a snapshot of every entity type in both contexts and, for audited ones, every column with its classification. A new entity or field fails until someone approves the snapshot.
- No new permission and no UI.
- No new retention policy.

**Out of scope**

- Rows already in `EFAuditEvents` and `SecurityAuditEvents` may hold raw emails, password hashes and security stamps. A separate issue will cover inspecting and purging them. Do not create it unless the user asks. Draft text:

> **Purge raw sensitive values from stored audit records**
> Before v1.4.1, EF audit records kept raw values in the list of changes, the primary key and the failure message, and kept unclassified values (including normalized emails and bowler dates of birth) everywhere. Inspect `SecurityAuditEvents` and `EFAuditEvents`, decide whether to delete or rewrite the affected rows, and decide whether any password hashes or security stamps need to be reset. The tables are meant to be write-only in production, so this needs separate access.

## Implementing this plan

**Read first, in this order:** this section; "Decisions locked in during scoping"; the "Commit plan"; then only the Phase 1 sections that the next commit needs (see the map below). Do not read the whole file: it is about 700 lines.

**When two parts disagree:** the decisions win, then the notes, then the code drafts, then issue #292 and older docs such as `docs/plans/auditing.md`. On a name that does not match the repo, the repo wins; fix the plan.

**State of the drafts:** none of the code has been compiled or run. The Audit.NET behaviour it relies on was checked on SQLite, not PostgreSQL. Expect to find out in these commits:

- Commit 5: analyzer complaints, and whether `PersonalDataAttribute` clashes with ASP.NET Identity's.
- Commit 7: the real column names. The drafts assume snake case in both contexts (`email`, `password_hash`, `claim_type`).
- Commit 7: that `UseOptIn().Include(type)` matches shared owned types on PostgreSQL as it did with `Include<T>()` on SQLite.
- Commit 7: not checked is whether the second write of an event replaces the first row in Azure Table Storage or adds one. It does not change the fix, since every write is scrubbed. Tell the user if you see duplicate rows; do not fix it here.
- Commit 8: the exact rows of the inventory snapshot.

**For each commit:**

1. Read its entry in the commit plan and the sections in the map.
2. Make the changes in this session.
3. Build: `dotnet build`.
4. Run only that commit's tests (command in the map). Integration tests need Docker running. Show failures, not whole logs.
5. Fix failures. If the code had to differ from the draft, update the plan.
6. Stage that commit's files by name (never `git add -A`) and commit with the subject from the commit plan, ending with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
7. Tick the box under "Progress", and include the plan file in that commit.

**After commit 9:** run the full suite (`dotnet test`; check each project's summary line) and tell the user. Do not push or open a PR until asked. The PR goes to `main` with the title prefix `[v1.4.1]`, milestone "v1.4.x: Bug Fixes".

**Do not:**

- Spawn subagents.
- Add a migration. A pending model change means something is wrong.
- Use `hotfix.yml` or a `hotfix/*` branch.
- Purge or rewrite stored audit rows, or create the follow-up issue, without being asked.
- Classify more fields than the decisions list (bowler names and business contact details stay public).
- Change the API or Hangfire audit beyond the shared mask and `SponsorContactInput`.

**Commit to section map.** Section names are headings under "Phase 1: API". `T` stands for `dotnet test --project tests/Neba.Api.Tests --filter-trait`.

| Commit | Sections | Tests to run |
|---|---|---|
| 1 | none | none |
| 2 | "Docs and version" (version line only) | build, then `.github/scripts/check-version-bump.sh --base main` |
| 3 | "Shared mask"; "Tests": `AuditPayloadScrubberTests` | `T "Component=Compliance"` |
| 4 | "Classification" | `T "Category=Unit"`, `T "Component=Auditing"`, the two pending-model-change checks |
| 5 | "Column classification"; "Entry scrubbing" (`AuditEntryScrubber` only); "Tests": the two new `Compliance` test files | `T "Category=Unit"` |
| 6 | "Failed saves"; "Tests": `AuditFailureSummaryTests` | `T "Component=Auditing"` and `T "Category=Unit"` |
| 7 | "Entry scrubbing" (`AuditEnrichmentAction`); "Configuration"; "Tests": `AuditEnrichmentActionTests`, both integration classes, "Existing tests to update" | `T "Component=Auditing"`, then `T "Category=Integration"` |
| 8 | "Tests": the guard, including the snapshot reading note | `T "Component=Auditing"` |
| 9 | "Docs and version" | build only |

In commit 7, write the integration tests first and run them against the unchanged action to see them fail. They will not compile against the new constructor, so write them with the old `new AuditEnrichmentAction(accessor)` call first, then add the logger argument with the change.

### Progress

- [x] 1. Add audit data classification plan
- [x] 2. Set version to 1.4.1
- [x] 3. Mask personal values that are not text
- [x] 4. Classify personal and private properties
- [x] 5. Classify audit columns from the EF model
- [x] 6. Summarize a failed save for audit
- [x] 7. Scrub every part of EF audit entries
- [ ] 8. Guard the audit classification inventory
- [ ] 9. Document audit classification

## Phase 1: API

Code draft, confirmed 2026-11-30. Phase 1 holds all the work. Nothing in it has been compiled yet.

### Shared mask

`src/Neba.Api/Compliance/AuditMask.cs` (new). A one-character value becomes `*`.

```csharp
namespace Neba.Api.Compliance;

/// <summary>Masks a personal value before it is written to an audit store.</summary>
internal static class AuditMask
{
    private const string NonText = "***";

    /// <summary>Safe to apply twice: an audit event is scrubbed on every write.</summary>
    public static object? Apply(object? value)
        => value switch
        {
            null => null,
            string { Length: 0 } => string.Empty,
            string { Length: 1 } => "*",
            string text => $"{text[0]}{new string('*', text.Length - 1)}",
            _ => NonText
        };
}
```

`src/Neba.Api/Compliance/AuditPayloadScrubber.cs` (edit). Replace the personal branch, delete the private `Mask` method, and add two simple types.

```csharp
if (property.GetCustomAttribute<PersonalDataAttribute>() is not null)
{
    result[property.Name] = AuditMask.Apply(value);

    continue;
}

// in IsSimpleType
|| underlyingType == typeof(DateOnly)
|| underlyingType == typeof(TimeOnly)
```

### Column classification

`src/Neba.Api/Compliance/AuditColumnClassification.cs` (new).

```csharp
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Reflection;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Compliance;

/// <summary>Ordered from least to most strict.</summary>
internal enum AuditSensitivity
{
    Public,
    Personal,
    Private
}

/// <summary>
/// Classifies each column of an entity type from the property that maps to it. A classification on
/// an owning navigation or complex property covers every column under it. A column missing from the
/// result matched no property, and its value must be dropped.
/// </summary>
internal static class AuditColumnClassification
{
    private static readonly ConcurrentDictionary<IEntityType, FrozenDictionary<string, AuditSensitivity>> Cache = new();

    public static IReadOnlyDictionary<string, AuditSensitivity> For(IEntityType entityType)
        => Cache.GetOrAdd(entityType, Build);

    private static FrozenDictionary<string, AuditSensitivity> Build(IEntityType entityType)
    {
        var columns = new Dictionary<string, AuditSensitivity>(StringComparer.Ordinal);

        Add(columns, entityType, StoreObjectIdentifier.Create(entityType, StoreObjectType.Table), OfOwnership(entityType));

        return columns.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static void Add(
        Dictionary<string, AuditSensitivity> columns,
        ITypeBase type,
        StoreObjectIdentifier? table,
        AuditSensitivity inherited)
    {
        foreach (var property in type.GetProperties())
        {
            var column = (table is { } identifier ? property.GetColumnName(identifier) : null)
                ?? property.GetColumnName();

            if (column is null)
            {
                continue;
            }

            // Shadow properties are keys EF adds itself. They carry no attribute and no inherited
            // classification, so a record still says which owner a row belongs to.
            var sensitivity = property.IsShadowProperty()
                ? AuditSensitivity.Public
                : Strictest(inherited, Of(property.PropertyInfo));

            columns[column] = columns.TryGetValue(column, out var existing)
                ? Strictest(existing, sensitivity)
                : sensitivity;
        }

        foreach (var complex in type.GetComplexProperties())
        {
            Add(columns, complex.ComplexType, table, Strictest(inherited, Of(complex.PropertyInfo)));
        }
    }

    private static AuditSensitivity OfOwnership(IEntityType entityType)
    {
        var result = AuditSensitivity.Public;

        for (var ownership = entityType.FindOwnership(); ownership is not null; ownership = ownership.PrincipalEntityType.FindOwnership())
        {
            result = Strictest(result, Of(ownership.PrincipalToDependent?.PropertyInfo));
        }

        return result;
    }

    private static AuditSensitivity Of(PropertyInfo? property)
    {
        if (property is null)
        {
            return AuditSensitivity.Public;
        }

        if (property.GetCustomAttribute<PrivateDataAttribute>() is not null)
        {
            return AuditSensitivity.Private;
        }

        return property.GetCustomAttribute<PersonalDataAttribute>() is not null
            ? AuditSensitivity.Personal
            : AuditSensitivity.Public;
    }

    private static AuditSensitivity Strictest(AuditSensitivity first, AuditSensitivity second)
        => first > second ? first : second;
}
```

`PersonalDataAttribute` may need the alias `ApplicationUser.cs` uses if the compiler reports a clash with ASP.NET Identity's.

### Entry scrubbing

`src/Neba.Api/Compliance/AuditEntryScrubber.cs` (new).

```csharp
using Audit.EntityFramework;

namespace Neba.Api.Compliance;

/// <summary>Applies column classifications to every value an EF audit entry carries.</summary>
internal static class AuditEntryScrubber
{
    public const string Redacted = "[redacted]";

    public static void Apply(EventEntry entry, IReadOnlyDictionary<string, AuditSensitivity> columns)
    {
        entry.Entity = null;
        entry.ValidationResults = null;

        Apply(entry.ColumnValues, columns);
        Apply(entry.PrimaryKey, columns);

        foreach (var change in entry.Changes ?? [])
        {
            change.OriginalValue = Value(change.ColumnName, change.OriginalValue, columns);
            change.NewValue = Value(change.ColumnName, change.NewValue, columns);
        }
    }

    private static void Apply(IDictionary<string, object>? values, IReadOnlyDictionary<string, AuditSensitivity> columns)
    {
        if (values is null)
        {
            return;
        }

        foreach (var column in values.Keys.ToList())
        {
            values[column] = Value(column, values[column], columns)!;
        }
    }

    private static object? Value(string column, object? value, IReadOnlyDictionary<string, AuditSensitivity> columns)
    {
        if (!columns.TryGetValue(column, out var sensitivity))
        {
            return Redacted;
        }

        return sensitivity switch
        {
            AuditSensitivity.Public => value,
            AuditSensitivity.Personal => AuditMask.Apply(value),
            _ => Redacted
        };
    }
}
```

`src/Neba.Api/Auditing/AuditEnrichmentAction.cs` (edit). The class gains a logger. Everything after the `if (auditEvent is not AuditEventEntityFramework efEvent)` block is replaced.

```csharp
internal sealed class AuditEnrichmentAction(
    IHttpContextAccessor httpContextAccessor,
    ILogger<AuditEnrichmentAction> logger)
{
    // OnEventSaving and the ActorId/CorrelationId code stay as they are.

    internal void Enrich(AuditEvent auditEvent)
    {
        // ...

        // Runs on every write of the event, not only the first: after a save, Audit.NET writes
        // database-generated values back onto the entries.
        foreach (var entry in efEvent.EntityFrameworkEvent.Entries)
        {
            Scrub(entry);
        }

        // Exception text can quote stored values, so only the interceptor's summary is kept.
        if (efEvent.EntityFrameworkEvent.ErrorMessage is not null)
        {
            efEvent.EntityFrameworkEvent.ErrorMessage =
                efEvent.CustomFields.TryGetValue(AuditFailureSummary.FieldName, out var summary)
                    ? summary?.ToString()
                    : AuditEntryScrubber.Redacted;
        }
    }

    [SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Audit scrubbing must never fail the save; an entry that cannot be classified loses its values.")]
    private void Scrub(EventEntry entry)
    {
        try
        {
            var columns = entry.GetEntry() is { } tracked
                ? AuditColumnClassification.For(tracked.Metadata)
                : FrozenDictionary<string, AuditSensitivity>.Empty;

            AuditEntryScrubber.Apply(entry, columns);
        }
        catch (Exception exception)
        {
            logger.LogAuditEntryScrubFailed(exception, entry.Name);
            AuditEntryScrubber.Apply(entry, FrozenDictionary<string, AuditSensitivity>.Empty);
        }
    }
}

internal static partial class AuditEnrichmentActionLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Failed to classify the audit entry for {EntityName}; its values were redacted.")]
    public static partial void LogAuditEntryScrubFailed(
        this ILogger<AuditEnrichmentAction> logger,
        Exception exception,
        string entityName);
}
```

The action stays a singleton registered as it is today. It is attached in `UseApiAuditMiddleware` (from `UseInfrastructure`); the only save before that is the role seeder, whose types are not audited.

### Failed saves

`src/Neba.Api/Auditing/AuditFailureSummary.cs` (new).

```csharp
using Npgsql;

namespace Neba.Api.Auditing;

/// <summary>Describes a failed save without any message text, which can quote stored values.</summary>
internal static class AuditFailureSummary
{
    public const string FieldName = "FailureSummary";

    public static string From(Exception exception)
    {
        var parts = new List<string>();

        for (var current = exception; current is not null; current = current.InnerException)
        {
            parts.Add(current.GetType().Name);

            if (current is PostgresException postgres)
            {
                parts.Add($"SqlState={postgres.SqlState}");

                if (postgres.ConstraintName is not null)
                {
                    parts.Add($"Constraint={postgres.ConstraintName}");
                }
            }
        }

        return string.Join("; ", parts);
    }
}
```

`src/Neba.Api/Database/Interceptors/PooledAuditSaveChangesInterceptor.cs` (edit). In both `SaveChangesFailed` and `SaveChangesFailedAsync`, call `SetFailureSummary(state, eventData.Exception)` before the `EndSaveChanges` call:

```csharp
// BeginSaveChanges returns no scope when nothing audited changed.
private static void SetFailureSummary(ScopeState state, Exception exception)
    => state.Scope?.SetCustomField(AuditFailureSummary.FieldName, AuditFailureSummary.From(exception));
```

`src/Neba.Api/Database/DatabaseConfiguration.cs` (edit, found in commit 7). `UseExceptionProcessor()` moves after `AddInterceptors(...)`. The processor throws from `SaveChangesFailed`, so when it ran first the audit interceptor never saw a constraint failure and the record was never finished. `AppDbContextFixture` in `Neba.TestFactory` takes the same order.

### Configuration

`src/Neba.Api/Auditing/AuditingConfiguration.cs` (edit). Add `using Neba.Api.Contacts.Domain;`. Keep the existing comment about `Name`, moved above the list.

```csharp
// Read by the setup below and by the classification inventory test. Every owned type of an
// audited entity must be listed: EF models each as its own entity type, and UseOptIn opts in
// per type.
internal static readonly IReadOnlyList<Type> AppDbContextAuditedTypes =
[
    typeof(Bowler), typeof(Name), typeof(BowlerMembership), typeof(Season), typeof(Tournament),
    typeof(Series), typeof(SeriesFinale), typeof(SeriesStage), typeof(StageOverride),
    typeof(PointsListOverride), typeof(SeriesPosition), typeof(SeriesPrize), typeof(SeriesPayout),
    typeof(OilPattern), typeof(HallOfFameInduction), typeof(HighAverageAward),
    typeof(HighBlockAward), typeof(BowlerOfTheYearAward), typeof(BowlingCenter),
    typeof(LaneConfiguration), typeof(LaneRange), typeof(Sponsor), typeof(ContactInfo),
    typeof(PhoneNumber), typeof(EmailAddress), typeof(Article), typeof(ArticleAttachment),
    typeof(PendingUpload), typeof(Squad), typeof(SquadScore), typeof(TournamentResult)
];

internal static readonly IReadOnlyList<Type> SecurityDbContextAuditedTypes =
[
    typeof(ApplicationUser), typeof(IdentityUserRole<Ulid>), typeof(IdentityUserClaim<Ulid>)
];

internal static void ConfigureAppDbContextAuditing()
{
    var optIn = Audit.EntityFramework.Configuration.Setup()
        .ForContext<AppDbContext>(auditConfig => auditConfig
            .AuditEventType("EF:{context}")
            // Entity objects are never attached; AuditEnrichmentAction classifies each column
            // from EF's own model.
            .IncludeEntityObjects(false)
            .ExcludeValidationResults(true))
        .UseOptIn();

    foreach (var type in AppDbContextAuditedTypes)
    {
        optIn.Include(type);
    }
}

// ConfigureSecurityDbContextAuditing takes the same shape over SecurityDbContextAuditedTypes.
```

### Classification

Each edited file needs `using Neba.Api.Contracts.Compliance;` where it lacks it.

`Features/Bowlers/Domain/Bowler.cs`:

```csharp
[PersonalData]
public DateOnly? DateOfBirth { get; internal set; }
```

`Features/Sponsors/Domain/ContactInfo.cs`: `[PersonalData]` on `Name`, `Phone` and `Email`.

`Security/Domain/ApplicationUser.cs`:

```csharp
/// <inheritdoc />
[PersonalData]
public override string? NormalizedEmail { get => base.NormalizedEmail; set => base.NormalizedEmail = value; }

/// <inheritdoc />
[PersonalData]
public override string? NormalizedUserName { get => base.NormalizedUserName; set => base.NormalizedUserName = value; }
```

`Encryption/EncryptedValue.cs`: `[PrivateData]` on `Value` and `Hash`.

`Neba.Api.Contracts/Sponsors/CreateSponsor/SponsorContactInput.cs`: `[PersonalData]` on `Name`, `PhoneNumber`, `Extension` and `Email`. Both sponsor create and edit use it.

Confirm no model change (the design-time factories need a connection string; it is never opened):

```bash
ConnectionStrings__bowlneba="Host=unused" dotnet ef migrations has-pending-model-changes --project src/Neba.Api --context AppDbContext
ConnectionStrings__bowlneba="Host=unused" dotnet ef migrations has-pending-model-changes --project src/Neba.Api --context SecurityDbContext
```

### Tests

All in `tests/Neba.Api.Tests`. New classes carry `[Component("Auditing")]` (the existing `AuditPayloadScrubberTests` stays `Compliance`), with `DisplayName`, AAA comments and Shouldly. Audit.NET setup is process-wide, so every integration class stays in `[Collection("AuditConfigurationSequential")]`.

**Unit: `Compliance/AuditEntryScrubberTests.cs` (new).** Build an `EventEntry` and a column map by hand:

| Case | Expect |
|---|---|
| Public column in `ColumnValues`, `PrimaryKey`, `Changes` | unchanged |
| Personal string in all three | masked, old and new |
| Personal `DateOnly` | `***` |
| Personal null | null |
| Private value | `[redacted]`, column kept |
| Column not in the map | `[redacted]`, column kept |
| Apply twice | same result as once |
| `Entity`, `ValidationResults` | null |

**Unit: `Compliance/AuditColumnClassificationTests.cs` (new).** A private test `DbContext` using `UseNpgsql("Host=unused")`, covering: scalar attribute; attribute on an owned navigation inherited by its columns but not by its shadow key; nested owned type inheriting from the top navigation; attribute on a complex property inherited at depth two; private beating inherited personal; and an `EncryptedValue<TKey>` owned type whose columns are private.

**Unit: `Auditing/AuditFailureSummaryTests.cs` (new).** A nested exception whose messages hold a secret: the summary has the type names and not the secret. Build a `PostgresException` with its public constructor and assert `SqlState=` and `Constraint=`.

**Unit: `Auditing/AuditEnrichmentActionTests.cs` (edit).** Pass `NullLogger<AuditEnrichmentAction>.Instance`. Delete the `SamplePayload` test and the "untouched when no entity" test; both describe the old behavior. Add: an entry with no tracked EF entry loses every value; a failed event takes the summary; a failed event with no summary becomes `[redacted]`.

**Unit: `Compliance/AuditPayloadScrubberTests.cs` (edit).** A `[PersonalData] DateOnly?` becomes `***`; a one-character personal string becomes `*`.

**Unit: `Auditing/AuditClassificationInventoryTests.cs` (new, the guard).**

```csharp
[UnitTest]
[Component("Auditing")]
public sealed class AuditClassificationInventoryTests
{
    private static AppDbContext AppContext()
        => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=unused").UseSnakeCaseNamingConvention().Options);

    private static SecurityDbContext SecurityContext()
        => new(new DbContextOptionsBuilder<SecurityDbContext>()
            .UseNpgsql("Host=unused").UseSnakeCaseNamingConvention().Options);

    [Fact(DisplayName = "Every entity and audited column should match the approved classification inventory")]
    public Task Inventory_ShouldMatchApprovedClassifications()
    {
        // Arrange
        using var app = AppContext();
        using var security = SecurityContext();

        // Act
        var inventory = Describe("app", app.Model, AuditingConfiguration.AppDbContextAuditedTypes)
            .Concat(Describe("security", security.Model, AuditingConfiguration.SecurityDbContextAuditedTypes))
            .ToList();

        // Assert
        return Verify(inventory);
    }

    [Fact(DisplayName = "Every owned type of an audited entity should be audited")]
    public void OwnedTypes_ShouldBeAudited_WhenTheirOwnerIs()
    {
        // Arrange
        using var app = AppContext();

        // Act
        var missing = app.Model.GetEntityTypes()
            .Where(type => type.FindOwnership() is { } ownership
                && AuditingConfiguration.AppDbContextAuditedTypes.Contains(ownership.PrincipalEntityType.ClrType)
                && !AuditingConfiguration.AppDbContextAuditedTypes.Contains(type.ClrType))
            .Select(type => type.Name)
            .ToList();

        // Assert
        missing.ShouldBeEmpty();
    }

    private static IEnumerable<string> Describe(string context, IModel model, IReadOnlyList<Type> audited)
        => model.GetEntityTypes()
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .SelectMany(type => audited.Contains(type.ClrType)
                ? AuditColumnClassification.For(type)
                    .OrderBy(column => column.Key, StringComparer.Ordinal)
                    .Select(column => $"{context} | {type.Name} | {column.Key} | {column.Value}")
                : [$"{context} | {type.Name} | not audited"]);
}
```

Read the received snapshot before approving it. It must show `date_of_birth`, `contact_name`, the contact phone and email columns, `email`, `normalized_email`, `user_name`, `normalized_user_name` and `phone_number` (security) as Personal, and `password_hash`, `security_stamp`, `concurrency_stamp` as Private. Nothing else should be classified.

**Integration: `Auditing/SecurityDbContextAuditIntegrationTests.cs` (edit).**

- In `InitializeAsync`, call `AuditingConfiguration.ConfigureSecurityDbContextAuditing()` instead of the local setup, and pass the logger to the action.
- Column keys are now `email` and `password_hash`. The create test expects `password_hash` to be `[redacted]`, not absent.
- Add create, update and delete cases that capture every write:

```csharp
private static List<string> RecordWrites()
{
    var writes = new List<string>();
    Audit.Core.Configuration.Setup()
        .UseDynamicProvider(provider => provider
            .OnInsert(auditEvent =>
            {
                writes.Add(auditEvent.ToJson());
                return Ulid.NewUlid();
            })
            .OnReplace((_, auditEvent) => writes.Add(auditEvent.ToJson())))
        .WithCreationPolicy(EventCreationPolicy.InsertOnStartReplaceOnEnd);
    return writes;
}

[Theory(DisplayName = "Security audit writes should never hold a raw email, hash or stamp")]
[InlineData("Insert")]
[InlineData("Update")]
[InlineData("Delete")]
public async Task SaveChanges_ShouldNeverRecordRawSecrets(string action)
{
    // Arrange
    var ct = TestContext.Current.CancellationToken;
    var user = ApplicationUserFactory.Create(userName: "pat@example.com", email: "pat@example.com");
    user.NormalizedEmail = "PAT@EXAMPLE.COM";
    user.NormalizedUserName = "PAT@EXAMPLE.COM";
    user.PasswordHash = "old-secret-hash";
    user.SecurityStamp = "old-secret-stamp";
    var writes = RecordWrites();
    await using var dbContext = securityDbContextFixture.CreateDbContext(_auditInterceptor);
    dbContext.Users.Add(user);

    if (action != "Insert")
    {
        await dbContext.SaveChangesAsync(ct);
        writes.Clear();

        if (action == "Update")
        {
            user.PasswordHash = "new-secret-hash";
            user.SecurityStamp = "new-secret-stamp";
            user.Email = "sam@example.com";
        }
        else
        {
            dbContext.Users.Remove(user);
        }
    }

    // Act
    await dbContext.SaveChangesAsync(ct);

    // Assert
    writes.ShouldNotBeEmpty();
    writes.ShouldAllBe(json => !json.Contains("secret", StringComparison.Ordinal)
        && !json.Contains("pat@example.com", StringComparison.OrdinalIgnoreCase)
        && !json.Contains("sam@example.com", StringComparison.OrdinalIgnoreCase));
    writes[^1].ShouldContain("password_hash");
    writes[^1].ShouldContain(action);
}
```

**Integration: `Auditing/AuditClassificationIntegrationTests.cs` (new, `AppDbContextFixture`).** Set up with `RecordWrites()`, `ResetCustomActions()`, the real `AuditEnrichmentAction` and `AuditingConfiguration.ConfigureAppDbContextAuditing()`. Seed through a context without the interceptor, except in the insert cases. Use distinctive values.

| Test | Data and change | Expect in every write |
|---|---|---|
| Bowler insert, update, delete (theory) | `BowlerFactory.Create(dateOfBirth: new DateOnly(1971, 3, 14))`; update sets `stored.DateOfBirth` and replaces `stored.Name` | no `1971-03-14`; `date_of_birth` present; the name in clear |
| Sponsor insert, update, delete (theory) | `SponsorFactory.Create(sponsorContact: ContactInfoFactory.Create(name: "Quentin Zephyr", phone: PhoneNumberFactory.Create(number: "8605550199"), email: EmailAddressFactory.Create("quentin.zephyr@example.com")), businessAddress: AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates), businessEmail: EmailAddressFactory.Create("office@example.com"))` | no raw contact name, number or email; business email and street in clear |
| Contact-only update | `Entry(stored).Reference(s => s.SponsorContact).TargetEntry!.Property(c => c.Name).CurrentValue = "Rowena Quill"` | one event; `contact_name` listed; neither name raw |
| Complex-only update | `Entry(stored).ComplexProperty(s => s.BusinessAddress).Property(a => a!.Street).CurrentValue = "9 Elm St"` | `Changes` lists the street column with old and new |
| Failed save | seed a sponsor, then add a second with the same slug | `SqlState=23505` and `Constraint=` present; `duplicate key` absent; no raw contact value |

**Existing tests to update.** `UserPermissionOverrideAuditIntegrationTests`: keys become `claim_type` and `claim_value`, and the action takes a logger. Run the whole `Component=Auditing` set; `EfAuditIntegrationTests` and `BowlerNameChangeAuditIntegrationTests` keep their own shorter setup and should pass unchanged.

No new test factory and no e2e mock change.

### Docs and version

- `Directory.Build.props`: `<Version>1.4.1</Version>`.
- `docs/architecture/backend.md`, "Application Auditing", guideline 5: EF entries are classified per column from the EF model by `AuditColumnClassification` (`ColumnValues`, `Changes`, `PrimaryKey`); API bodies still use `AuditPayloadScrubber`. A new entity or field needs the inventory snapshot approved, and a new owned type must be added to `AuditingConfiguration`'s list.
- `docs/plans/auditing.md`: in the Phase 1 list, replace the opt-in lists and the "scrubbed `ColumnValues`" wording with a pointer to the two lists and the same rules.

## Phase 2: UI

No UI work, confirmed 2026-11-30. This fix has no screen, route or response change.

## Commit plan

Confirmed 2026-11-30. Paths are under `src/Neba.Api` and `tests/Neba.Api.Tests` unless they start with another folder.

1. **Add audit data classification plan**
   - `docs/plans/audit-data-classification.md`
   - Records the decisions before any code changes.
2. **Set version to 1.4.1**
   - `Directory.Build.props`
   - The PR to `main` fails without a higher version.
3. **Mask personal values that are not text**
   - `Compliance/AuditMask.cs` (new), `Compliance/AuditPayloadScrubber.cs`, `Compliance/AuditPayloadScrubberTests.cs`
   - Dates and nested values passed through unmasked. This must land before anything is marked personal.
4. **Classify personal and private properties**
   - `Features/Bowlers/Domain/Bowler.cs`, `Features/Sponsors/Domain/ContactInfo.cs`, `Security/Domain/ApplicationUser.cs`, `Encryption/EncryptedValue.cs`, `src/Neba.Api.Contracts/Sponsors/CreateSponsor/SponsorContactInput.cs`
   - People's data was unmarked. Check that neither context has a pending model change.
5. **Classify audit columns from the EF model**
   - `Compliance/AuditColumnClassification.cs`, `Compliance/AuditEntryScrubber.cs` (new), `Compliance/AuditColumnClassificationTests.cs`, `Compliance/AuditEntryScrubberTests.cs` (new)
   - The two pure pieces, reviewed apart from the wiring.
6. **Summarize a failed save for audit**
   - `Auditing/AuditFailureSummary.cs` (new), `Database/Interceptors/PooledAuditSaveChangesInterceptor.cs`, `Auditing/AuditFailureSummaryTests.cs` (new)
   - The summary must exist before the action starts replacing error text.
7. **Scrub every part of EF audit entries**
   - `Auditing/AuditEnrichmentAction.cs`, `Auditing/AuditingConfiguration.cs`, `Database/DatabaseConfiguration.cs`, `tests/Neba.TestFactory/Infrastructure/AppDbContextFixture.cs`
   - Tests: `Auditing/AuditEnrichmentActionTests.cs`, `Auditing/SecurityDbContextAuditIntegrationTests.cs`, `Auditing/AuditClassificationIntegrationTests.cs` (new), `Auditing/UserPermissionOverrideAuditIntegrationTests.cs`
   - Write the integration tests first and see them fail. The action and the owned-type opt-ins land together, or owned values drop out of the records in between.
8. **Guard the audit classification inventory**
   - `Auditing/AuditClassificationInventoryTests.cs` and its approved `.verified.txt` (new)
   - A new entity or field must be reviewed. Read the snapshot before approving it.
9. **Document audit classification**
   - `docs/architecture/backend.md`, `docs/plans/auditing.md`
   - Tells the next ticket how to classify what it adds.

The branch already holds one unrelated commit, "Update .gitignore", which will be part of the same PR.

Each commit message ends with `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
