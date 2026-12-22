# NEBA Website - Architecture Reference

> **For Coding Agents**: This document defines architectural patterns and decisions for the NEBA Website API. Follow these guidelines when generating or modifying code.

---

This document serves as a reference for AI assistants (Claude, Copilot) working on the NEBA Website codebase. It captures architectural decisions, domain modeling patterns, and implementation guidelines established during design discussions.

---

## Agent Collaboration Protocol

**Critical**: This project requires a collaborative, question-driven workflow. The developer has strong software design vocabulary and can articulate requirements clearly. Leverage this.

### Before Writing Code

1. **Propose approaches and get confirmation** before implementing — don't assume
2. **Explain trade-offs** when multiple valid approaches exist
3. **Question your own recommendations** — if you're suggesting something, explain why it's the right choice for this context

### When Reviewing or Modifying Code

1. **Be critical of existing code** — identify violations of these architectural patterns
2. **Be critical of your own generated code** — review it against these guidelines before presenting
3. **Explain changes** — when modifying existing code, explain what's changing and why
4. **Ask clarifying questions** when requirements are ambiguous rather than making assumptions

### Communication Style

- State facts directly without unnecessary explanation
- The developer is proficient in .NET — don't over-explain fundamentals
- When asked, provide recommendations with reasoning
- Use precise terminology

---

## Overview

NEBA Website is a centralized platform for the New England Bowlers Association. It handles tournament operations, enforces NEBA and USBC rules, and manages governance and membership.

### Technology Stack

- **Runtime**: .NET 11
- **Backend**: ASP.NET Core Web API with Fast Endpoints
- **Frontend**: Blazor (single application with public/admin areas)
- **Database**: PostgreSQL (with consideration for document store as appropriate)
- **ORM**: Entity Framework Core with EF Core Identity
- **Local Development**: .NET Aspire
- **Production**: Azure (App Service, Monitor, Key Vault, Blob Storage, Maps)
- **Background Jobs**: Hangfire
- **API Documentation**: Scalar (via Fast Endpoints)

### Architecture Principles

- **Vertical Slice Architecture**: Each feature is a self-contained slice that co-locates domain types, application logic, and data access in one folder — no separate layer projects
- **Domain-Driven Design**: Tactical patterns (aggregates, entities, value objects, domain events) live within each feature's `Domain/` subfolder; shared cross-cutting base types in `Neba.Api/Domain/`
- **CQRS**: Command/Query separation with handlers co-located in their feature slice folder; handlers inject `AppDbContext` directly — no repository abstraction
- **Single API Project**: `Neba.Api` contains all backend logic — no separate Domain, Application, or Infrastructure projects; reduces indirection for current scale (~1k members, 1-2 tournaments/month, ~10k visits/month)
- **Feature Isolation**: Feature domains do not cross-reference each other's domain objects; cross-feature references use shared IDs (e.g., `BowlerId`) or application-level orchestration within handlers

---

## Project Structure

```text
src/
├── Neba.Api/
│   ├── Domain/                           # Shared cross-cutting domain base types
│   │   ├── AggregateRoot.cs
│   │   ├── IDomainEvent.cs
│   │   └── ...
│   ├── Features/
│   │   ├── Seasons/
│   │   │   ├── Domain/                   # Season aggregate and domain types
│   │   │   │   ├── Season.cs
│   │   │   │   ├── SeasonId.cs
│   │   │   │   ├── HighAverageAward.cs
│   │   │   │   └── ...
│   │   │   ├── ListSeasons/              # One folder per use case
│   │   │   │   ├── ListSeasonsEndpoint.cs
│   │   │   │   ├── ListSeasonsQuery.cs
│   │   │   │   ├── ListSeasonsQueryHandler.cs
│   │   │   │   ├── ListSeasonsSummary.cs
│   │   │   │   └── SeasonDto.cs
│   │   │   └── SeasonsEndpointGroup.cs
│   │   ├── Tournaments/
│   │   │   ├── Domain/
│   │   │   ├── GetTournament/
│   │   │   ├── ListTournamentsInSeason/
│   │   │   └── TournamentsEndpointGroup.cs
│   │   ├── Bowlers/
│   │   ├── BowlingCenters/
│   │   ├── Sponsors/
│   │   ├── HallOfFame/
│   │   ├── Awards/
│   │   ├── Stats/
│   │   └── Documents/
│   ├── Database/                         # EF Core DbContext and entity configurations
│   ├── Messaging/                        # IQueryHandler<,> / ICommandHandler<,>
│   ├── Caching/                          # FusionCache setup and decorators
│   ├── BackgroundJobs/                   # Hangfire job definitions
│   ├── Storage/                          # Azure Blob Storage
│   ├── Clock/                            # IDateTimeProvider / TimeProvider
│   ├── Telemetry/                        # Tracing, metrics
│   ├── ErrorHandling/                    # ProblemDetails configuration
│   ├── OpenApi/                          # Scalar / Swagger config
│   ├── DomainConfiguration.cs            # DI: domain services (e.g., validation services)
│   ├── ApplicationConfiguration.cs       # DI: handlers, application services (e.g., stats calculators)
│   ├── InfrastructureConfiguration.cs    # DI: database, caching, storage, background jobs
│   └── Program.cs
├── Neba.Api.Contracts/                   # Request/Input/Response records + Refit interfaces (shared with Blazor)
│   ├── Seasons/
│   ├── Tournaments/
│   └── Common/
│       ├── CollectionResponse.cs
│       └── PaginationResponse.cs
├── Neba.Website.Server/                  # Blazor Web App (Interactive Auto mode)
├── Neba.Website.Client/                  # Blazor WebAssembly client project
├── Neba.AppHost/                         # .NET Aspire AppHost
└── Neba.ServiceDefaults/                 # .NET Aspire service defaults
```

### What Lives in a Vertical Slice

| Location | Responsibility |
| -------- | -------------- |
| `Features/{Feature}/Domain/` | Aggregate, entity, value object, domain event, and error class types for this feature |
| `Features/{Feature}/{UseCase}/` | Endpoint, Query/Command, Handler, DTO, Validator, and Summary for one use case |
| `Domain/` (top-level in `Neba.Api`) | Shared base types: `AggregateRoot`, `IDomainEvent` |
| `Database/` | `AppDbContext`, EF Core entity configurations, migrations |
| `Messaging/` | `IQueryHandler<,>`, `ICommandHandler<,>` interfaces and handler scanning registration |
| `Caching/`, `Clock/`, `Storage/`, etc. | Infrastructure concerns (FusionCache, time provider, Blob Storage, etc.) |
| `Neba.Api.Contracts` | `Request/Input/Response` records and Refit interfaces shared between API and Blazor |

### Namespace Boundaries

Feature domain types live in `Neba.Api.Features.{Feature}.Domain`. Features must not reference each other's domain types directly. Cross-cutting needs go through:

- Shared IDs from the owning feature's domain namespace (e.g., `BowlerId` from `Neba.Api.Features.Bowlers.Domain`) — imported by reference only, like a typed foreign key
- Domain events (dispatched by the aggregate, handled in-process)
- Application-level orchestration within handler code

### Build Configuration

**Directory.Build.props** at the repository root defines shared build settings:

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
  </PropertyGroup>
</Project>
```

**Central Package Management** via `Directory.Packages.props`:

```xml
<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
  </PropertyGroup>
  <ItemGroup>
    <PackageVersion Include="ErrorOr" Version="2.0.1" />
    <PackageVersion Include="FastEndpoints" Version="5.33.0" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore" Version="10.0.0" />
    <!-- All package versions defined here -->
  </ItemGroup>
</Project>
```

**In project files**, reference packages without versions:

```xml
<ItemGroup>
  <PackageReference Include="ErrorOr" />
  <PackageReference Include="FastEndpoints" />
</ItemGroup>
```

**Benefits**:

- Single source of truth for package versions
- Consistent versions across all projects
- Easier dependency updates
- Prevents version drift between projects

### Dependency Injection Organization

Three configuration files in the project root own DI registration, split by concern:

```csharp
// Neba.Api/ApplicationConfiguration.cs
public static class ApplicationConfiguration
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddApplication()
        {
            services.AddMessaging();  // Scans and registers all IQueryHandler/ICommandHandler implementations
            services.AddServices();   // Feature-specific singletons (e.g., stats calculators)
            return services;
        }
    }
}

// Neba.Api/DomainConfiguration.cs — domain services (e.g., TournamentValidationService)
// Neba.Api/InfrastructureConfiguration.cs — database, caching, storage, background jobs
```

**In Program.cs**:

```csharp
builder.Services
    .AddDomain()
    .AddApplication();

builder.AddInfrastructure();
```

**Guidelines**:

- Handler registration is convention-based via `AddMessaging()` — no manual per-handler registration
- Feature-specific service registrations are `internal` and called from the appropriate configuration file
- Infrastructure registration takes `WebApplicationBuilder` (not just `IServiceCollection`) because it configures Aspire resources

---

## Domain Modeling

### Ubiquitous Language: Bowler vs Member

**Bowler** is the core entity representing a person. **Member** is a status/relationship that a Bowler has with the organization.

Rationale:

- "There were 200 bowlers at the tournament" (not "200 members")
- "How many members we have" (bowlers with current membership)
- A person can bowl without being a member (pays higher fee)
- A person can be a member without bowling (though rare in practice)
- Membership is temporal - expires yearly, can lapse, can be renewed

```csharp
public class Bowler : AggregateRoot
{
    public BowlerId Id { get; }
    public string FirstName { get; }
    public string LastName { get; }
    public DateOnly DateOfBirth { get; }
    public Address Address { get; }
    
    private readonly List<Membership> _memberships = [];
    public IReadOnlyList<Membership> Memberships => _memberships.AsReadOnly();
    
    public Membership? CurrentMembership => _memberships.FirstOrDefault(m => m.IsCurrent);
    public bool IsMember => CurrentMembership is not null;
    public bool IsGuest => !IsMember && !_memberships.Any(m => m.EndedWithinYears(2));
    
    public int Age => CalculateAge(DateOfBirth);
    public decimal DistanceFrom(BowlingCenter center) => /* calculation */;
}

public class Membership : Entity
{
    public BowlerId BowlerId { get; }
    public MembershipYear Year { get; }
    public MembershipType Type { get; }  // Standard, Military, etc.
    public DateOnly StartDate { get; }
    public DateOnly ExpirationDate { get; }
    public bool IsCurrent => /* date logic */;
}
```

### Entity Identity Strategy

From a DDD perspective, there is no difference between natural keys and surrogate keys - the identity is whatever the domain says it is.

**Surrogate Key (ULID)**:

- Used when no stable natural key exists
- Example: `BowlerId` wraps a ULID
- Lives in the owning feature's domain namespace (e.g., `Neba.Api.Features.Bowlers.Domain`) and is imported by other features that need the cross-context reference
- Is a strongly-typed value object with a factory method

**Natural Key** (see [ADR-0005](../adr/0005-shadow-db-pk-for-natural-key-aggregates.md)):

- Used when a stable, always-present natural key exists
- The natural key value object **is** the domain identity — no wrapper ID type is created
- Example: `BowlingCenter` uses `CertificationNumber` directly; no `BowlingCenterId` exists
- The database PK is a shadow `int` property (`db_id`) configured in EF Core only — never exposed on the domain model
- Cross-aggregate references use the natural key value object in domain code; EF Core resolves FKs via the shadow int

```csharp
// SharedKernel — surrogate key
[StronglyTypedId("ulid-full")]
public record BowlerId;

// Natural-key aggregate — no wrapper type; the value object is the identity
// BowlingCenter.CertificationNumber is its domain identity (no BowlingCenterId exists)
```

```csharp
public sealed class BowlingCenter
    : AggregateRoot
{
    // CertificationNumber is the domain identity — no Id property
    public CertificationNumber CertificationNumber { get; init; }
    public string Name { get; init; }
    public BowlingCenterStatus Status { get; init; }
    // ...
}
```

### Aggregate Base Class

Minimal base class for domain event mechanics only. No identity property - each aggregate defines its own identity shape.

```csharp
public interface IAggregateRoot
{
    IReadOnlyList<IDomainEvent> DomainEvents { get; }
    void ClearDomainEvents();
}

public abstract class AggregateRoot : IAggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];
    
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();
    
    protected void AddDomainEvent(IDomainEvent domainEvent) => 
        _domainEvents.Add(domainEvent);
    
    public void ClearDomainEvents() => _domainEvents.Clear();
}
```

`AddDomainEvent` is `protected` - only the aggregate itself can raise events, maintaining encapsulation.

### Foreign Key Strategy

**Owned entities** (child entities within an aggregate):

- FK references parent's database PK (int, auto-generated, shadow property)
- Example: `TournamentChampion` → `Tournament`

**Aggregate references** (one aggregate pointing to another):

- For **surrogate-key** aggregates: the domain property holds the typed ID (e.g., `BowlerId`)
- For **natural-key** aggregates: the domain property holds the natural key value object (e.g., `CertificationNumber`); EF Core maps this to the shadow int FK in the database via a value converter

```csharp
public class Tournament
    : AggregateRoot
{
    public TournamentId Id { get; }
    public CertificationNumber VenueCertificationNumber { get; }  // Cross-aggregate reference to BowlingCenter

    private readonly List<TournamentChampion> _champions = [];
    public IReadOnlyList<TournamentChampion> Champions => _champions.AsReadOnly();
}

public class TournamentChampion  // Owned entity - FK to Tournament's DB PK
{
    public BowlerId BowlerId { get; }
    public ChampionshipType Type { get; }
}
```

### Domain Events

Still valuable without modules - they decouple concerns within the monolith:

- Side effects that shouldn't be in the aggregate (send email, update read model)
- Eventual consistency for non-critical operations
- Handlers are in-process, same transaction boundary available

Dispatch via `SaveChangesAsync` interceptor or pipeline behavior.

```csharp
public class Tournament 
    : AggregateRoot
{
    public void Complete(IReadOnlyList<BowlerId> championIds)
    {
        // Domain logic, validation...
        Status = TournamentStatus.Completed;
        
        AddDomainEvent(new TournamentCompleted(Id, championIds));
    }
}
```

---

## Type Design

### Value Objects

Value object representation depends on whether EF Core needs to materialize the type.

#### Persisted Value Objects (EF Core Owned/Complex Types)

Use `sealed record class` for value objects stored in the database. EF Core can bind to private constructors on classes, enabling the factory method pattern while allowing proper materialization.

```csharp
public sealed record Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    private Money(decimal amount, string currency)
        => (Amount, Currency) = (amount, currency);

    public static ErrorOr<Money> Create(decimal amount, string currency)
    {
        if (amount < 0)
            return Error.Validation("Money.Amount.Negative", "Amount cannot be negative");
        if (string.IsNullOrWhiteSpace(currency))
            return Error.Validation("Money.Currency.Required", "Currency is required");
        if (currency.Length != 3)
            return Error.Validation("Money.Currency.InvalidFormat", "Currency must be ISO 4217 code");

        return new Money(amount, currency);
    }
}
```

Configure as owned type in EF Core:

```csharp
modelBuilder.Entity<Tournament>().OwnsOne(t => t.EntryFee);
```

#### Non-Persisted Value Objects

Use `readonly record struct` for value objects that don't need EF Core materialization (DTOs, command parameters, transient calculations). This provides stack allocation and prevents defensive copies.

```csharp
public readonly record struct DateRange
{
    public DateOnly Start { get; }
    public DateOnly End { get; }

    private DateRange(DateOnly start, DateOnly end)
        => (Start, End) = (start, end);

    public static ErrorOr<DateRange> Create(DateOnly start, DateOnly end)
    {
        if (end < start)
            return Error.Validation("DateRange.End.BeforeStart", "End date must be after start date");

        return new DateRange(start, end);
    }
}
```

#### When to Use Each

| Use `sealed record class`                     | Use `readonly record struct`                |
| --------------------------------------------- | ------------------------------------------- |
| Persisted by EF Core (owned/complex types)    | Not persisted (DTOs, commands, transient)   |
| Needs private constructor + factory method    | Simple value types without complex creation |
| Larger objects                                | Small (≤16 bytes)                           |

**Why the distinction**: EF Core materializes entities by calling constructors and setting properties. For structs, it uses `default(T)` which bypasses any private constructor. Classes allow EF Core to bind to private constructors, preserving invariants during database reads.

#### Strongly-Typed IDs

Continue using the `[StronglyTypedId]` source generator. The generator handles EF Core value converters, so IDs work correctly regardless of underlying representation.

### Sealed Classes

Seal classes by default unless explicitly designed for inheritance.

```csharp
// Correct - sealed by default
public sealed class TournamentService { }

// Correct - explicitly designed for inheritance (rare)
public abstract class AggregateRoot { }

// Incorrect - unsealed without reason
public class TournamentService { }
```

**Why seal**:

- Communicates design intent
- Enables JIT devirtualization (performance)
- Prevents unintended inheritance chains
- Records are classes — seal them too: `public sealed record TournamentDto`

**Exceptions**:

- Abstract base classes designed for inheritance (`AggregateRoot`)
- Framework requirements that mandate unsealed classes

### DateTime vs DateTimeOffset

Use `DateTimeOffset` instead of `DateTime` for representing points in time. `DateTimeOffset` carries its UTC offset explicitly, eliminating ambiguity.

```csharp
// Correct - unambiguous, serializes with offset
public DateTimeOffset CreatedAt { get; }
public DateTimeOffset? LastModified { get; }

// Incorrect - DateTimeKind can be lost during serialization/deserialization
public DateTime CreatedAt { get; }
```

**When `DateTime` is still appropriate**:

- `DateOnly` / `TimeOnly` when you only need date or time (preferred over `DateTime` for those cases)
- Interop with APIs that require `DateTime`

**Guidelines**:

- Properties, parameters, and return types: `DateTimeOffset`
- Clock abstractions (`IDateTimeProvider`): return `DateTimeOffset`
- Database columns: `timestamptz` in PostgreSQL maps naturally to `DateTimeOffset`
- Serialization: `.ToString("o")` produces `2026-02-16T12:00:00.0000000+00:00`

### Immutable Collections for Static Data

Use `FrozenDictionary<TKey, TValue>` and `FrozenSet<T>` for lookup data that's initialized once and never changes. These collections optimize for read performance after construction.

```csharp
// Correct - frozen collection for static lookup
private static readonly FrozenDictionary<string, TournamentType> TypesByCode =
    new Dictionary<string, TournamentType>
    {
        ["O"] = TournamentType.Open,
        ["S"] = TournamentType.Senior,
        ["W"] = TournamentType.Women,
        ["J"] = TournamentType.Junior
    }.ToFrozenDictionary();

private static readonly FrozenSet<string> ValidStateCodes =
    new[] { "MA", "CT", "RI", "NH", "VT", "ME" }.ToFrozenSet();

// Incorrect - regular dictionary for static data
private static readonly Dictionary<string, TournamentType> TypesByCode = new()
{
    ["O"] = TournamentType.Open,
    // ...
};
```

**When to use**:

- Configuration lookup tables initialized at startup
- Enum-like mappings (code → value, value → display name)
- Validation sets (valid codes, allowed values)
- Any `static readonly` dictionary or set

**When not to use**:

- Collections that change after initialization
- Small collections (< 5 items) where overhead isn't justified
- Hot paths where construction cost matters (construct once, reuse)

### Span and Memory Types

Use `Span<T>` and `ReadOnlySpan<T>` for high-performance buffer operations without heap allocation.

```csharp
// Correct - span for parsing without allocation
public static bool TryParseScore(ReadOnlySpan<char> input, out int score)
{
    return int.TryParse(input.Trim(), out score) && score >= 0 && score <= 300;
}

// Correct - span for substring operations
public static ReadOnlySpan<char> GetFirstName(ReadOnlySpan<char> fullName)
{
    var spaceIndex = fullName.IndexOf(' ');
    return spaceIndex >= 0 ? fullName[..spaceIndex] : fullName;
}

// Incorrect - allocating strings unnecessarily
public static bool TryParseScore(string input, out int score)
{
    return int.TryParse(input.Trim(), out score) && score >= 0 && score <= 300;
}
```

**When to use**:

- Parsing and validation of user input
- String manipulation without intermediate allocations
- Buffer processing (reading/writing binary data)
- Hot paths in domain logic

**Limitations**:

- Cannot be used in async methods or stored in fields
- Use `Memory<T>` when you need to store or pass to async code

### ValueTask for Hot Paths

Use `ValueTask<T>` instead of `Task<T>` for async methods that frequently complete synchronously (cache hits, buffered I/O).

```csharp
// Correct - ValueTask for cached data
public ValueTask<TournamentDto?> GetCachedAsync(TournamentId id, CancellationToken ct)
{
    if (_cache.TryGetValue(id, out var cached))
        return ValueTask.FromResult<TournamentDto?>(cached);

    return new ValueTask<TournamentDto?>(LoadFromDatabaseAsync(id, ct));
}

// Incorrect - Task when synchronous path is common
public Task<TournamentDto?> GetCachedAsync(TournamentId id, CancellationToken ct)
{
    if (_cache.TryGetValue(id, out var cached))
        return Task.FromResult<TournamentDto?>(cached);  // Allocates unnecessarily

    return LoadFromDatabaseAsync(id, ct);
}
```

**When to use**:

- Methods with caching where cache hits are common
- I/O operations with buffering
- Interface methods that may have synchronous implementations

**When not to use**:

- Public API contracts (prefer `Task<T>` for simplicity)
- Methods that always go async (no benefit, adds complexity)
- When the result will be awaited multiple times (ValueTask can only be awaited once)

### Static Pure Functions

Prefer `static` methods for pure functions that don't access instance state. This communicates intent and enables compiler optimizations.

```csharp
// Correct - static for pure calculation
public static decimal CalculateHandicap(int average, int basis, decimal factor)
{
    if (average >= basis) return 0;
    return (basis - average) * factor;
}

// Correct - static local function
public void ProcessScores(IEnumerable<int> scores)
{
    var adjusted = scores.Select(static s => AdjustScore(s));
    // ...

    static int AdjustScore(int score) => Math.Min(score, 300);
}

// Incorrect - instance method that doesn't use instance state
public decimal CalculateHandicap(int average, int basis, decimal factor)
{
    return (basis - average) * factor;
}
```

**When to use `static`**:

- Pure calculations with no side effects
- Utility/helper methods
- Lambda expressions that don't capture variables (`static s => ...`)
- Local functions that don't access enclosing scope

**Benefits**:

- Compiler prevents accidental `this` capture
- Enables certain JIT optimizations
- Documents that the method is self-contained

### Deferred Enumeration

Be explicit about when enumeration occurs. Materialize sequences when you need to iterate multiple times or when the source may change.

```csharp
// Correct - explicit materialization when needed
public IReadOnlyList<TournamentDto> GetFiltered(IEnumerable<Tournament> tournaments)
{
    return tournaments
        .Where(t => t.Status == TournamentStatus.Active)
        .Select(t => new TournamentDto { /* ... */ })
        .ToList();  // Materialize once
}

// Correct - return IEnumerable when caller controls enumeration
public IEnumerable<int> GetScores(Tournament tournament)
{
    foreach (var squad in tournament.Squads)
    {
        foreach (var score in squad.Scores)
        {
            yield return score.Total;
        }
    }
}

// Incorrect - multiple enumeration of deferred sequence
public void ProcessTournaments(IEnumerable<Tournament> tournaments)
{
    if (!tournaments.Any()) return;  // First enumeration
    var count = tournaments.Count(); // Second enumeration
    foreach (var t in tournaments)   // Third enumeration
    {
        // ...
    }
}

// Incorrect - returning query that may execute multiple times
public IEnumerable<TournamentDto> GetActive()
{
    return _context.Tournaments
        .Where(t => t.Status == TournamentStatus.Active)
        .Select(t => new TournamentDto { /* ... */ });
    // Each enumeration hits the database!
}
```

**Guidelines**:

- Use `IReadOnlyList<T>` or `IReadOnlyCollection<T>` for materialized results
- Use `IEnumerable<T>` only when deferred execution is intentional
- Call `.ToList()` or `.ToArray()` before returning from repository methods
- Avoid multiple enumeration — materialize once if iterating multiple times

### Concurrency Primitives

When shared state requires synchronization, prefer simpler primitives. Use this hierarchy (simplest first):

| Primitive | Use When |
| --------- | -------- |
| Immutable data | State never changes after construction |
| `lock` statement | Simple mutual exclusion, short critical sections |
| `SemaphoreSlim` | Async-compatible locking, limiting concurrency |
| `Channel<T>` | Producer-consumer patterns |
| `Interlocked` | Single atomic operations on primitives |
| `ReaderWriterLockSlim` | Many readers, few writers (rare in practice) |

```csharp
// Correct - SemaphoreSlim for async locking
private readonly SemaphoreSlim _semaphore = new(1, 1);

public async Task UpdateCacheAsync(string key, string value, CancellationToken ct)
{
    await _semaphore.WaitAsync(ct);
    try
    {
        _cache[key] = value;
    }
    finally
    {
        _semaphore.Release();
    }
}

// Correct - Channel for producer-consumer
private readonly Channel<ScoreUpdate> _updates = Channel.CreateBounded<ScoreUpdate>(100);

public async ValueTask QueueUpdateAsync(ScoreUpdate update, CancellationToken ct)
{
    await _updates.Writer.WriteAsync(update, ct);
}

// Incorrect - lock in async code
private readonly object _lock = new();

public async Task UpdateCacheAsync(string key, string value)
{
    lock (_lock)  // Blocks thread, can't await inside
    {
        _cache[key] = value;
    }
}
```

**Guidelines**:

- Prefer immutability over synchronization
- Use `lock` only for synchronous code with very short critical sections
- Use `SemaphoreSlim` for async code or when you need to limit concurrency
- Use `Channel<T>` for decoupling producers and consumers
- Avoid `ReaderWriterLockSlim` unless profiling shows contention with many readers

---

## CQRS Implementation

### Commands

- Use domain entities
- Go through repositories
- Return `ErrorOr<T>` for Result pattern

### Queries

- Return DTOs directly from query repositories
- Projections happen in the repository (`.Select()`)
- No need to load full aggregates

### Handler Pattern

Each handler implements `IQueryHandler<TQuery, TResponse>` or `ICommandHandler<TCommand, TResponse>` and lives in the same use case folder as its query/command type. Handlers inject `AppDbContext` directly — there is no repository abstraction.

**Query handler** — inject `AppDbContext`, project to DTO inline with `AsNoTracking()`:

```csharp
internal sealed class ListSeasonsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListSeasonsQuery, IReadOnlyCollection<SeasonDto>>
{
    private readonly IQueryable<Season> _seasons = appDbContext.Seasons.AsNoTracking();

    public async Task<IReadOnlyCollection<SeasonDto>> HandleAsync(
        ListSeasonsQuery query, CancellationToken ct)
        => await _seasons
            .OrderByDescending(s => s.StartDate)
            .Select(s => new SeasonDto
            {
                Id = s.Id,
                Description = s.Description,
                StartDate = s.StartDate,
                EndDate = s.EndDate
            })
            .ToListAsync(ct);
}
```

**Command handler** — load aggregate from DbContext, call domain methods, save:

```csharp
internal sealed class AssignHighBlockAwardCommandHandler(AppDbContext appDbContext)
    : ICommandHandler<AssignHighBlockAwardCommand, ErrorOr<Success>>
{
    public async Task<ErrorOr<Success>> HandleAsync(
        AssignHighBlockAwardCommand command, CancellationToken ct)
    {
        var season = await appDbContext.Seasons.FindAsync([command.SeasonId], ct);
        if (season is null)
            return SeasonErrors.SeasonNotFound;

        var result = season.AddHighBlockWinner(command.BowlerId, command.Score, command.Games);
        if (result.IsError) return result;

        await appDbContext.SaveChangesAsync(ct);
        return Result.Success;
    }
}
```

**Cross-feature data**: When a handler needs data owned by another feature, inject the relevant `DbSet<T>` or `IQueryable<T>` directly. The handler coordinates; feature domains do not reach into each other.

### DTOs and Contracts

- **DTOs**: Defined in the use case folder, returned by query handlers, shaped for the use case; never reused across feature slices
- **Inputs/Responses** (`Neba.Api.Contracts`): API contract shared with Blazor

Mapping:

- Handler projects entity → DTO inline (no separate mapper)
- Endpoint maps DTO → Response inline

Start with fewer mapping layers. Add abstraction when there's a reason.

### API Clients (Refit)

Refit interfaces live in `Neba.Api.Contracts` alongside the Inputs/Responses they reference. This keeps the full API contract in one place.

```csharp
// Neba.Api.Contracts/Tournaments/ITournamentApi.cs
public interface ITournamentApi
{
    [Get("/tournaments")]
    Task<IReadOnlyList<TournamentListResponse>> GetAll();
    
    [Get("/tournaments/{id}")]
    Task<TournamentResponse> GetById(string id);
    
    [Post("/tournaments")]
    Task<TournamentResponse> Create([Body] CreateTournamentInput input);
}
```

**Registration** (in Blazor client):

```csharp
builder.Services
    .AddRefitClient<ITournamentApi>()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri("https+http://api"));
```

The `https+http://api` URI uses Aspire's service discovery to resolve the API endpoint.

---

## Entity Framework Core Patterns

### NoTracking by Default

Configure DbContext to disable change tracking globally. Most queries are read-only.

```csharp
public class NebaDbContext : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
    }
}
```

For write operations, either:

- Use `.AsTracking()` on queries that load entities for modification
- Explicitly call `.Update(entity)` before `SaveChangesAsync()`

```csharp
// Option 1: Opt-in to tracking
var tournament = await _context.Tournaments
    .AsTracking()
    .FirstOrDefaultAsync(t => t.Id == id, ct);

// Option 2: Explicit update (when entity came from elsewhere)
_context.Tournaments.Update(tournament);
await _context.SaveChangesAsync(ct);
```

### Bulk Operations

Use `ExecuteUpdateAsync()` and `ExecuteDeleteAsync()` for efficient single-statement operations instead of loading entities:

```csharp
// Correct - single SQL statement
await _context.Tournaments
    .Where(t => t.Status == TournamentStatus.Draft && t.Date < cutoffDate)
    .ExecuteDeleteAsync(ct);

// Incorrect - loads all entities, then deletes one by one
var tournaments = await _context.Tournaments
    .Where(t => t.Status == TournamentStatus.Draft && t.Date < cutoffDate)
    .ToListAsync(ct);
_context.Tournaments.RemoveRange(tournaments);
await _context.SaveChangesAsync(ct);
```

### Split Queries for Multiple Includes

Use `AsSplitQuery()` to prevent Cartesian explosion when including multiple collections:

```csharp
var tournament = await _context.Tournaments
    .Include(t => t.Squads)
    .Include(t => t.Champions)
    .AsSplitQuery()  // Generates separate queries instead of one massive join
    .FirstOrDefaultAsync(t => t.Id == id, ct);
```

When to use:

- Multiple `.Include()` calls on collection navigation properties
- Large datasets where Cartesian product would multiply rows

When to avoid:

- Single includes
- When you need transactional consistency across all data (split queries are separate round-trips)

### Migration Management

Use EF Core CLI exclusively. Never manually edit migration files.

```bash
dotnet ef migrations add AddTournamentChampions
dotnet ef migrations remove
dotnet ef database update
dotnet ef migrations script --idempotent  # For production SQL
```

### Transient Failure Handling

Wrap database operations in execution strategies for retry handling:

```csharp
var strategy = _context.Database.CreateExecutionStrategy();

await strategy.ExecuteAsync(async () =>
{
    await using var transaction = await _context.Database.BeginTransactionAsync(ct);

    // Multiple operations...

    await _context.SaveChangesAsync(ct);
    await transaction.CommitAsync(ct);
});
```

### Row Limits on Queries

Always limit result sets to prevent unbounded queries. Define sensible defaults and enforce maximum limits.

```csharp
// Correct - explicit limit with sensible default
public async Task<IReadOnlyList<TournamentDto>> GetUpcomingAsync(
    int limit = 20,
    CancellationToken ct = default)
{
    const int maxLimit = 100;
    var effectiveLimit = Math.Min(limit, maxLimit);

    return await _context.Tournaments
        .Where(t => t.Date >= DateOnly.FromDateTime(DateTime.UtcNow))
        .OrderBy(t => t.Date)
        .Take(effectiveLimit)
        .Select(t => new TournamentDto { /* ... */ })
        .ToListAsync(ct);
}

// Correct - paginated query
public async Task<PaginatedResult<BowlerDto>> SearchAsync(
    string? searchTerm,
    int page = 1,
    int pageSize = 20,
    CancellationToken ct = default)
{
    const int maxPageSize = 100;
    var effectivePageSize = Math.Min(pageSize, maxPageSize);

    var query = _context.Bowlers.AsQueryable();

    if (!string.IsNullOrWhiteSpace(searchTerm))
        query = query.Where(b => b.LastName.Contains(searchTerm));

    var totalCount = await query.CountAsync(ct);

    var items = await query
        .OrderBy(b => b.LastName)
        .Skip((page - 1) * effectivePageSize)
        .Take(effectivePageSize)
        .Select(b => new BowlerDto { /* ... */ })
        .ToListAsync(ct);

    return new PaginatedResult<BowlerDto>(items, totalCount, page, effectivePageSize);
}

// Incorrect - unbounded query
public async Task<IReadOnlyList<TournamentDto>> GetAllAsync(CancellationToken ct)
{
    return await _context.Tournaments
        .Select(t => new TournamentDto { /* ... */ })
        .ToListAsync(ct);  // Could return millions of rows
}
```

**Guidelines**:

- Every query method must have a limit (explicit parameter or hardcoded)
- Enforce maximum limits even if caller requests more
- Use pagination for list endpoints
- Log warnings when max limit is applied

### Common Pitfalls

| Pitfall                                            | Solution                                      |
| -------------------------------------------------- | --------------------------------------------- |
| Forgetting `.Update()` with NoTracking             | Use `.AsTracking()` or explicit `.Update()`   |
| N+1 queries                                        | Use `.Include()` for eager loading            |
| Querying inside loops                              | Batch fetch before loop                       |
| Multiple DbContext instances with same entity      | Use single scoped DbContext                   |
| Unbounded queries without limits                   | Always use `.Take()` with enforced maximums   |

---

## API Design

> **Management Portal:** endpoints that serve portal pages also follow [management-portal.md](management-portal.md).

### Fast Endpoints Structure

Each endpoint in its own use case folder with endpoint, summary, validator, command/query, and handler — all co-located:

```text
Neba.Api/Features/
├── Tournaments/
│   ├── TournamentsEndpointGroup.cs
│   ├── Domain/                              # Tournament aggregate and domain types
│   ├── CreateTournament/
│   │   ├── CreateTournamentEndpoint.cs
│   │   ├── CreateTournamentSummary.cs
│   │   ├── CreateTournamentValidator.cs
│   │   ├── CreateTournamentCommand.cs
│   │   └── CreateTournamentCommandHandler.cs
│   ├── GetTournament/
│   └── ListTournamentsInSeason/
├── Seasons/
├── Bowlers/
└── BowlingCenters/
```

### Contracts Layer

Contracts follow a Request/Input/Response pattern organized by use case:

**Requests wrap Inputs** (for commands):

```csharp
namespace Neba.Api.Contracts.Tournaments.CreateTournament;

/// <summary>
/// Tournament details input
/// </summary>
public record TournamentInput
{
    /// <summary>
    /// The name of the tournament
    /// </summary>
    /// <example>Spring Classic 2026</example>
    public string TournamentName { get; init; } = string.Empty;

    /// <summary>
    /// Tournament start date
    /// </summary>
    public DateTime StartDate { get; init; }

    /// <summary>
    /// Tournament location
    /// </summary>
    public string Location { get; init; } = string.Empty;

    /// <summary>
    /// Maximum number of participants
    /// </summary>
    public int MaxParticipants { get; init; }
}

/// <summary>
/// Request to create a new tournament
/// </summary>
public record CreateTournamentRequest
{
    /// <summary>
    /// Tournament details to create
    /// </summary>
    public TournamentInput Tournament { get; init; } = new();
}
```

**Responses**:

```csharp
namespace Neba.Api.Contracts.Tournaments.GetTournament;

/// <summary>
/// Full tournament details response
/// </summary>
public record TournamentResponse
{
    public Guid TournamentId { get; init; }
    public string TournamentName { get; init; } = string.Empty;
    public DateTime StartDate { get; init; }
    public string Location { get; init; } = string.Empty;
    public int MaxParticipants { get; init; }
    public int CurrentParticipants { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}
```

**Common Response Wrappers** (in `Neba.Api.Contracts.Common`):

```csharp
public record CollectionResponse<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int TotalCount { get; init; }
}

public record PaginationResponse<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}
```

**Refit Interfaces**:

```csharp
namespace Neba.Api.Contracts.Tournaments;

public interface ITournamentsApi
{
    [Post("/api/tournaments")]
    Task<TournamentResponse> CreateTournamentAsync(
        [Body] CreateTournamentRequest request,
        CancellationToken cancellationToken = default);

    [Get("/api/tournaments/{id}")]
    Task<TournamentResponse> GetTournamentAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    [Get("/api/tournaments")]
    Task<PaginationResponse<TournamentSummaryResponse>> ListTournamentsAsync(
        [Query] ListTournamentsRequest request,
        CancellationToken cancellationToken = default);

    [Delete("/api/tournaments/{id}")]
    Task DeleteTournamentAsync(
        Guid id,
        CancellationToken cancellationToken = default);
}
```

### JSON Serialization

Use System.Text.Json with source generators for AOT compatibility and improved performance. Define a `JsonSerializerContext` in the Contracts project.

```csharp
// Neba.Api.Contracts/NebaJsonContext.cs
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(CreateTournamentRequest))]
[JsonSerializable(typeof(TournamentResponse))]
[JsonSerializable(typeof(PaginationResponse<TournamentSummaryResponse>))]
[JsonSerializable(typeof(CollectionResponse<TournamentSummaryResponse>))]
// Add all request/response types...
public partial class NebaJsonContext : JsonSerializerContext { }
```

**Registration**:

```csharp
// In API Program.cs
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, NebaJsonContext.Default);
});

// In Blazor for Refit
builder.Services
    .AddRefitClient<ITournamentApi>(new RefitSettings
    {
        ContentSerializer = new SystemTextJsonContentSerializer(
            new JsonSerializerOptions { TypeInfoResolver = NebaJsonContext.Default })
    });
```

**Why source generators**:

- Compile-time serialization code generation (no runtime reflection)
- Required for Native AOT deployment
- Better performance for high-throughput scenarios
- Catches serialization issues at compile time

**Maintenance**:

- Add new contract types to the `[JsonSerializable]` attributes as they're created
- Use `JsonSerializerOptions` consistently across API and Blazor

### Endpoint Implementation

```csharp
namespace Neba.Api.Tournaments.CreateTournament;

public class CreateTournamentEndpoint
    : Endpoint<CreateTournamentRequest, TournamentResponse>
{
    private readonly ICommandHandler<CreateTournamentCommand, TournamentDto> _handler;

    public CreateTournamentEndpoint(ICommandHandler<CreateTournamentCommand, TournamentDto> handler)
    {
        _handler = handler;
    }

    public override void Configure()
    {
        Post("/api/tournaments");
        Group<TournamentEndpointGroup>();
        Version(1);
        Roles("TournamentManager", "Admin");
        Tags("Tournaments", "Authenticated");

        Description(b => b
            .WithName("CreateTournament")
            .Produces<TournamentResponse>(201, "application/json")
            .ProducesProblemDetails(400, "application/problem+json")
            .ProducesProblemDetails(409, "application/problem+json"));
    }

    public override async Task HandleAsync(
        CreateTournamentRequest req,
        CancellationToken ct)
    {
        // Map Request -> Command
        var command = new CreateTournamentCommand(
            req.Tournament.TournamentName,
            req.Tournament.StartDate,
            req.Tournament.Location,
            req.Tournament.MaxParticipants);

        var result = await _handler.HandleAsync(command, ct);

        // Handle errors
        if (result.IsError)
        {
            AddError(result.FirstError.Description, result.FirstError.Code);
            await Send.ErrorsAsync(statusCode: StatusCodes.Status409Conflict, ct);
            return;
        }

        // Map DTO -> Response
        var response = new TournamentResponse
        {
            TournamentId = result.Value.TournamentId,
            TournamentName = result.Value.TournamentName,
            // ... map remaining properties
        };

        await SendCreatedAtAsync<GetTournamentEndpoint>(
            new { id = response.TournamentId },
            response,
            cancellation: ct);
    }
}
```

### Endpoint Groups

```csharp
namespace Neba.Api.Tournaments;

public class TournamentEndpointGroup : Group
{
    public TournamentEndpointGroup()
    {
        Configure("api/tournaments", ep =>
        {
            ep.Description(x => x
                .ProducesProblemDetails(401, "application/problem+json")
                .ProducesProblemDetails(403, "application/problem+json")
                .ProducesProblemDetails(429, "application/problem+json"));
        });
    }
}
```

### Summary Classes

Summary classes provide OpenAPI documentation and live alongside the endpoint:

```csharp
namespace Neba.Api.Tournaments.CreateTournament;

public class CreateTournamentSummary : Summary<CreateTournamentEndpoint>
{
    public CreateTournamentSummary()
    {
        Summary = "Create a new bowling tournament";

        Description = """
            Creates a new tournament in the NEBA system.

            The tournament will be validated against business rules:
            - Tournament name must be unique
            - Start date must be in the future
            - Max participants must be between 8 and 256
            """;

        ExampleRequest = new CreateTournamentRequest
        {
            Tournament = new TournamentInput
            {
                TournamentName = "Spring Classic 2026",
                StartDate = new DateTime(2026, 4, 15),
                Location = "Boston, MA",
                MaxParticipants = 128
            }
        };

        Response<TournamentResponse>(201, "Tournament created successfully", example: new()
        {
            TournamentId = Guid.Parse("a1b2c3d4-e5f6-4a5b-8c9d-0e1f2a3b4c5d"),
            TournamentName = "Spring Classic 2026",
            // ... example values
        });

        Response<ProblemDetails>(400, "Validation errors occurred");
        Response<ProblemDetails>(409, "Business rule conflict");
    }
}
```

### Validation Strategy

**FluentValidation** (via Fast Endpoints) for structural validation only:

```csharp
public class CreateTournamentValidator : Validator<CreateTournamentRequest>
{
    public CreateTournamentValidator()
    {
        RuleFor(x => x.Tournament.TournamentName)
            .NotEmpty()
            .WithMessage("Tournament name is required")
            .MaximumLength(200);

        RuleFor(x => x.Tournament.StartDate)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("Start date must be in the future");

        RuleFor(x => x.Tournament.MaxParticipants)
            .InclusiveBetween(8, 256);
    }
}
```

**Validation scope**:

- ✅ Required fields, length constraints, range validation, format validation
- ❌ Cross-property validation (handler)
- ❌ Database lookups (handler)
- ❌ Business rules (domain or handler)

**Domain entities** handle business rule validation and return `ErrorOr<T>` for failures.

### Query Parameter Handling

```csharp
public record ListTournamentsRequest
{
    [QueryParam, BindFrom("location")]
    public string? Location { get; init; }

    [QueryParam, BindFrom("startDateFrom")]
    public DateTime? StartDateFrom { get; init; }

    [QueryParam, BindFrom("page")]
    public int Page { get; init; } = 1;

    [QueryParam, BindFrom("pageSize")]
    public int PageSize { get; init; } = 20;
}
```

Rules:

- Use flat query strings (not nested objects)
- Use camelCase for parameter names
- Use `[QueryParam]` and `[BindFrom]` attributes

### Error Handling

Errors flow as `ErrorOr<T>` from domain and handler code. The API translates to ProblemDetails (RFC 9457) via FastEndpoints' built-in `UseProblemDetails()` configuration.

**ProblemDetails configuration** is in `ErrorHandlingConfiguration.cs`:

```csharp
options.UseProblemDetails(problemDetailsOptions =>
{
    problemDetailsOptions.AllowDuplicateErrors = true;
    problemDetailsOptions.IndicateErrorCode = true;
    problemDetailsOptions.IndicateErrorSeverity = true;
    problemDetailsOptions.TypeValue = "https://www.rfc-editor.org/rfc/rfc9457";
    problemDetailsOptions.TitleTransformer = problemDetails => problemDetails.Status switch
    {
        400 => "Bad Request",
        404 => "Not Found",
        409 => "Conflict",
        _ => problemDetails.Title
    };
});
```

**Returning errors from endpoints** — use `AddError()` + `Send.ErrorsAsync()` to flow `ErrorOr<T>` errors through the ProblemDetails pipeline:

```csharp
if (result.IsError)
{
    AddError(result.FirstError.Description, result.FirstError.Code);
    await Send.ErrorsAsync(statusCode: StatusCodes.Status404NotFound, ct);
    return;
}
```

This produces a ProblemDetails response with the error code (via `IndicateErrorCode = true`), `traceId` (via `ErrorHandlingConfiguration`), and RFC 9457 structure automatically.

**Error response rules**:

- Always return ProblemDetails for any error (400, 401, 403, 404, 409, 500, etc.)
- Use `AddError()` + `Send.ErrorsAsync(statusCode)` for handler/domain errors from `ErrorOr<T>` results
- Map `ErrorType` to the appropriate HTTP status code at the endpoint level
- Validation errors return 400 automatically via FastEndpoints validators
- Unhandled exceptions return 500 via `GlobalExceptionHandler`
- Include `errorCode` for domain/business errors (automatic via `IndicateErrorCode = true`)

#### Error Code Convention

Error codes follow the `Entity.ErrorCode` pattern (PascalCase, dot-separated). See [ADR-0004](../adr/0004-error-code-naming-convention.md) for the full decision record.

| Source | Pattern | Example |
| ------ | ------- | ------- |
| Domain / handler errors | `Entity.ErrorCode` | `Document.NotFound`, `Tournament.AlreadyStarted` |
| Value object validation | `Entity.Property.Rule` | `Money.Amount.Negative`, `Money.Currency.InvalidFormat` |
| Infrastructure errors | `Service.Operation.ErrorKind` | `GoogleDrive.GetDocument.HttpError` |

Error classes are named `{Entity}Errors`, are `internal static`, and live in the feature's `Domain/` folder or alongside the handler that uses them:

```csharp
internal static class DocumentErrors
{
    public static Error DocumentNotFound(string documentName)
        => Error.NotFound(
            code: "Document.NotFound",
            description: $"Document with name '{documentName}' was not found.");
}
```

### Authentication & Authorization

All endpoints must explicitly configure authorization:

```csharp
public override void Configure()
{
    Post("/api/tournaments");

    // Explicitly configure auth - one of:
    AllowAnonymous();
    Roles("TournamentManager", "Admin");
    Policies("CanManageTournaments");

    // Never leave auth unspecified
}
```

**Tags for visibility**:

```csharp
// Public endpoint
Tags("Tournaments", "Public");
AllowAnonymous();

// Authenticated endpoint
Tags("Tournaments", "Authenticated");
Roles("TournamentManager");

// Admin endpoint
Tags("Tournaments", "Admin");
Roles("Admin");
```

- EF Core Identity for user management
- Role-based authorization (Admin, Scorer, etc.)
- Day 1: Admin-only authentication
- Future: Public user registration

Endpoints return what they return - not different data based on auth. Access is controlled at the endpoint level.

### Rate Limiting

Configuration via appsettings.json:

```json
{
  "RateLimiting": {
    "General": {
      "Anonymous": { "PermitLimit": 100, "Window": "00:01:00" },
      "Authenticated": { "PermitLimit": 1000, "Window": "00:01:00" }
    },
    "PerEndpoint": {
      "CreateTournament": { "PermitLimit": 10, "Window": "00:01:00" }
    }
  }
}
```

Rules:

- Rate limit by IP for anonymous requests
- Rate limit by authenticated user for authenticated requests
- Per-endpoint limits use the endpoint's `WithName()` value
- ProblemDetails returned for 429

### Versioning

Header-based versioning via `X-Api-Version`:

```csharp
// V1 (default - no header required)
public class CreateTournamentEndpoint : Endpoint<CreateTournamentRequest, TournamentResponse>
{
    public override void Configure()
    {
        Post("/api/tournaments");
        Version(1);
    }
}

// V2 (requires X-Api-Version: 2 header)
public class CreateTournamentEndpointV2 : Endpoint<CreateTournamentRequestV2, TournamentResponse>
{
    public override void Configure()
    {
        Post("/api/tournaments");
        Version(2);
    }
}
```

Versioning rules:

- V1 is default (no header required)
- All other versions require explicit header
- When V1 is sunset, rename `CreateTournamentEndpointV2` → `CreateTournamentEndpoint` but keep `Version(2)`

**Deprecation**:

```csharp
public override void Configure()
{
    Post("/api/tournaments");
    Version(1);
    Tags("Tournaments", "Authenticated", "Deprecated");
    Deprecate(removedOn: new DateTime(2027, 1, 1));
}
```

### Response Caching

Response caching is handled via **FusionCache (decorated query handlers)**, not at the API endpoint level. Do not use Fast Endpoints' `ResponseCache()` method.

Current implementation details:

- Cached queries are decorated by `CachedQueryHandlerDecorator<TQuery, TResponse>`.
- Cache payloads must be serialization-safe DTO shapes. Avoid storing domain SmartEnum types directly in cached DTO properties; map those values to primitives (for example, `Status.Name` as `string`).
- If a cache entry cannot be deserialized (`JsonException` or deserialization-related `NotSupportedException`), the decorator logs a warning, executes the inner handler, and rewrites the cache entry with fresh data.
- This self-heals stale distributed cache entries created by older payload shapes without requiring endpoint-level changes.

### Idempotency

Not currently implemented for POST commands. When implementing in the future, Fast Endpoints supports idempotency via headers if needed.

### Real-time Endpoints

Squad-level boundaries for live scoring:

- **SSE**: Public score viewing (`/squads/{id}/live-scores`)
- **WebSocket**: Score entry by operators (`/squads/{id}/scores`)

Squads run one at a time within a tournament (no overlap).

### XML Documentation

Enable in .csproj:

```xml
<PropertyGroup>
  <GenerateDocumentationFile>true</GenerateDocumentationFile>
  <NoWarn>$(NoWarn);1591</NoWarn>
</PropertyGroup>
```

All public contracts (requests, responses, inputs) must have XML comments with `<summary>` and `<example>` tags.

### Endpoint Checklist

When creating a new endpoint:

- [ ] Use case folder created with all files (Endpoint, Summary, Validator if needed)
- [ ] Contracts created in Api.Contracts (Request/Input, Response)
- [ ] Request wraps Input (for commands)
- [ ] All contracts have XML documentation comments
- [ ] Endpoint inherits from `Endpoint<TRequest, TResponse>`
- [ ] `Configure()` method includes:
  - [ ] HTTP verb and route (RESTful)
  - [ ] Group configured
  - [ ] Version specified (defaults to 1)
  - [ ] Authorization explicit (AllowAnonymous, Roles, or Policies)
  - [ ] Tags with domain and visibility
  - [ ] Description with `WithName()` (required)
  - [ ] Produces/ProducesProblemDetails for all status codes
- [ ] `HandleAsync()` maps Request → Command/Query → Response
- [ ] Errors use `AddError()` + `Send.ErrorsAsync(statusCode)` for ProblemDetails responses
- [ ] Validator only validates structural rules (no business logic)
- [ ] Summary class with examples for request and all responses
- [ ] Refit interface updated
- [ ] Integration tests written

---

## External Integrations

### USBC API (Bowling Centers)

Monthly background job (Hangfire):

1. Query USBC API for New England centers
2. New certs → Create `BowlingCenter` with `Source = UsbcApi`
3. Existing certs → Update name only (not address - USBC data can be incorrect)
4. Missing from response → Mark as `Closed`

### Third-Party Registration

External vendor is source of truth (from their point of view) for registrations. They call our api endpoint when registration completes.

Domain language:

- **Reservation**: Intent to bowl, received from third party (may be prepaid or pay on-site)
- **Check-in**: Confirmation at the tournament site

### Other Integrations

- Google Docs (bylaws display)
- Azure Blob Storage (tournament documents, photos)
- Challonge (bracket management for finals)
- Azure Maps (distance calculations for priority registration)

---

## Stats Implementation

### The Challenge

| Period     | Data Available                                 |
|:----------:|:-----------------------------------------------|
| 2004-2018  | Summary only (aggregated stats per bowler)     |
| 2019+      | Granular (individual scores, can recalculate)  |

### Solution: Stats as a Read Model

`BowlerSeasonStats` entity with a source discriminator:

```csharp
public class BowlerSeasonStats 
    : Entity
{
    public BowlerId BowlerId { get; }
    public int Season { get; }
    public StatsSource Source { get; }  // Legacy | Calculated
    public decimal Average { get; }
    public int HighBlock { get; }
    public int TournamentCount { get; }
    public int TotalPins { get; }
    public int TotalGames { get; }
}

public enum StatsSource
{
    Legacy,     // Imported summary data, read-only
    Calculated  // Derived from granular tournament data
}
```

### Recalculation Flow

On tournament completion, recalculate stats for participants only:

```csharp
public class TournamentCompletedHandler 
    : IDomainEventHandler<TournamentCompleted>
{
    public async Task Handle(TournamentCompleted event)
    {
        var tournament = await _tournamentRepository.GetById(event.TournamentId);
        var participantIds = tournament.GetParticipantBowlerIds();
        
        foreach (var bowlerId in participantIds)
        {
            await _statsService.RecalculateForSeason(bowlerId, tournament.Season);
        }
    }
}

public class StatsService
{
    public async Task RecalculateForSeason(BowlerId bowlerId, int season)
    {
        var existingStats = await _statsRepository.GetByBowlerAndSeason(bowlerId, season);
        
        // Never touch legacy data
        if (existingStats?.Source == StatsSource.Legacy)
        {
            return;
        }
        
        var scores = await _scoreRepository.GetByBowlerAndSeason(bowlerId, season);
        
        var stats = new BowlerSeasonStats(
            bowlerId,
            season,
            StatsSource.Calculated,
            average: scores.Sum(s => s.TotalPins) / (decimal)scores.Sum(s => s.Games),
            highBlock: scores.Max(s => s.BlockTotal),
            tournamentCount: scores.Select(s => s.TournamentId).Distinct().Count(),
            totalPins: scores.Sum(s => s.TotalPins),
            totalGames: scores.Sum(s => s.Games)
        );
        
        await _statsRepository.Upsert(stats);
    }
}
```

Career stats combine both sources transparently.

---

## Testing Strategy

### Test Project Structure

```text
tests/
├── Neba.TestFactory/           # Shared test infrastructure (factories, fixtures, traits)
├── Neba.Api.Tests/             # All backend tests: domain, application, infrastructure, and API endpoints
├── Neba.Website.Tests/         # UI tests (bUnit, services, JS interop)
├── e2e/                        # Playwright E2E tests (TypeScript)
└── js/                         # Jest tests for JS modules
```

All test projects reference `Neba.TestFactory` for shared factories, fixtures, and trait attributes.

### Test Traits

Tests are categorized using custom xUnit v3 trait attributes defined in `Neba.TestFactory`:

```csharp
// Category traits
[UnitTest]         // Category=Unit
[IntegrationTest]  // Category=Integration

// Component trait - feature/functionality being tested
[Component("Tournaments")]
[Component("Tournaments.Registration")] // sub-component
```

**Usage:**

```csharp
[UnitTest]
[Component("Tournaments.Registration")]
public class RegisterBowlerCommandTests
{
    [Fact]
    public void Should_Fail_When_Squad_At_Capacity() { }
}

[IntegrationTest]
[Component("Tournaments")]
public class TournamentRepositoryTests : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task GetById_Returns_Tournament_With_Squads() { }
}
```

**Component naming**: Use feature folder names (e.g., `Tournaments`, `Bowlers`). Add sub-component when testing specific functionality (e.g., `Tournaments.Registration`, `Tournaments.Scoring`).

### Filtering Tests

Filter by trait using `dotnet test` or `dotnet run`:

```bash
# Using dotnet test
dotnet test --filter "Category=Unit"
dotnet test --filter "Category=Integration"
dotnet test --filter "Component=Tournaments"
dotnet test --filter "Category=Unit&Component=Tournaments.Registration"

# Using dotnet run (note the -- to pass args to test runner)
dotnet run --project tests/Neba.Api.Tests -- --filter "Category=Unit"

# Running the executable directly
./Neba.Api.Tests --filter "Category=Unit"

# xUnit v3 query filter language
dotnet run -- --filter-query "[Category=Unit]"
```

**CI usage**: Run in separate jobs for faster feedback and clear failure attribution:

```yaml
- name: Run Unit Tests
  run: dotnet test --filter "Category=Unit"

- name: Run Integration Tests
  run: dotnet test --filter "Category=Integration"
```

### Test Naming & Display Names

All tests must have explicit display names for clarity in test runners and CI output. Method names follow the pattern: `<MethodName>_Should<ExpectedOutcome>_When<Condition>`

**Facts**: Use `DisplayName` parameter:

```csharp
[Fact(DisplayName = "Should fail when squad is at capacity")]
public void RegisterBowler_ShouldFail_WhenSquadAtCapacity() { }
```

**Theories**: Use `DisplayName` on the theory and `TestDisplayName` on each `[InlineData]`:

```csharp
[Theory(DisplayName = "Should validate tournament type eligibility")]
[InlineData(TournamentType.Senior, 49, false, TestDisplayName = "Senior tournament rejects bowler under 50")]
[InlineData(TournamentType.Senior, 50, true, TestDisplayName = "Senior tournament accepts bowler at 50")]
[InlineData(TournamentType.Open, 25, true, TestDisplayName = "Open tournament accepts any age")]
public void ValidateEligibility_ShouldVerifyAge_WhenTournamentTypeRequiresAge(TournamentType type, int age, bool expected) { }
```

**MemberData/ClassData**: Include display name in the test data or use descriptive method names:

```csharp
[Theory(DisplayName = "Should calculate handicap correctly")]
[MemberData(nameof(HandicapTestCases))]
public void CalculateHandicap_ShouldComputeCorrectValue_WhenGivenAverageAndBasis(int average, int basis, decimal factor, int expected) { }

public static TheoryData<int, int, decimal, int> HandicapTestCases => new()
{
    { 180, 220, 0.8m, 32 },  // (220 - 180) * 0.8 = 32
    { 200, 220, 0.8m, 16 },  // (220 - 200) * 0.8 = 16
    { 220, 220, 0.8m, 0 },   // No handicap at basis
};
```

**Why display names matter**:

- Test output is readable without parsing method names
- CI logs clearly show what failed
- Non-technical stakeholders can understand test coverage

### Unit Tests

- xUnit v3, Moq, Shouldly
- Domain logic and business rules
- Command/query handlers
- Use `Factory.Create()` for test data
- Mark with `[UnitTest]` trait
- Use `NullLogger<T>` instead of mocking `ILogger<T>` — simpler and avoids mock setup complexity
- **Always use `MockBehavior.Strict`** — fails fast on unexpected calls, making tests more reliable

```csharp
// Correct - use NullLogger and MockBehavior.Strict
var mockApi = new Mock<IApiClient>(MockBehavior.Strict);
var sut = new TournamentService(
    mockApi.Object,
    NullLogger<TournamentService>.Instance);

// Incorrect - don't mock ILogger
var mockLogger = new Mock<ILogger<TournamentService>>();
var sut = new TournamentService(mockApi.Object, mockLogger.Object);

// Incorrect - missing MockBehavior.Strict
var mockApi = new Mock<IApiClient>();
```

### Test Data Factories

Factories live in `Neba.TestFactory` and provide two approaches:

- **`Create`**: For unit tests. Pass only the properties relevant to the test - everything else gets valid defaults. This makes tests self-documenting.
- **`Bogus`**: For integration tests. Generates realistic random data using the Bogus library.

```csharp
public static class TournamentFactory
{
    // Valid defaults
    public const string ValidName = "Spring Classic";
    public static readonly DateOnly ValidDate = new(2025, 6, 15);
    public static readonly TournamentType ValidType = TournamentType.Open;
    
    public static Tournament Create(
        TournamentId? id = null,
        string? name = null,
        DateOnly? date = null,
        TournamentType? type = null,
        BowlingCenter? venue = null,
        IReadOnlyList<Squad>? squads = null)
    {
        return new Tournament(
            id ?? TournamentId.New(),
            name ?? ValidName,
            date ?? ValidDate,
            type ?? ValidType,
            venue ?? BowlingCenterFactory.Create(),
            squads ?? SquadFactory.Bogus(3)
        );
    }
    
    public static IReadOnlyList<Tournament> Bogus(int count, int? seed = null)
    {
        var faker = new Faker<Tournament>()
            .CustomInstantiator(f => new Tournament(
                TournamentId.New(),
                f.Commerce.ProductName(),
                f.Date.FutureDateOnly(),
                f.PickRandom<TournamentType>(),
                BowlingCenterFactory.Bogus(seed: f.Random.Int()).First(),
                SquadFactory.Bogus(f.Random.Int(1, 5), seed: f.Random.Int())
            ));
        
        if (seed.HasValue)
        {
            faker.UseSeed(seed.Value);
        }
        
        return faker.Generate(count);
    }
}
```

**Factory Guidelines**:

- Every property on `Create` is nullable with a default of `null`
- Unspecified properties get valid defaults (constants defined in the factory)
- Related entities use their corresponding factory's `Create` method
- Collections default to 3 items
- Use `CustomInstantiator` to avoid requiring public default constructors

**Unit Test Usage** - Only pass what matters for the test:

```csharp
// Testing senior tournament eligibility - only type matters
var tournament = TournamentFactory.Create(type: TournamentType.Senior);

// Testing tournament naming rules - only name matters
var tournament = TournamentFactory.Create(name: "");

// Testing venue assignment - only venue matters
var tournament = TournamentFactory.Create(
    venue: BowlingCenterFactory.Create(status: BowlingCenterStatus.Closed)
);
```

**Integration Test Usage** - Generate realistic data:

```csharp
// Random single item
var tournament = TournamentFactory.Bogus();

// Multiple random items
var tournaments = TournamentFactory.Bogus(count: 10);

// Reproducible random data for consistent test runs
var tournaments = TournamentFactory.Bogus(count: 10, seed: 12345);
```

### Mapping Tests with Verify

Use Verify (snapshot testing) to catch unmapped properties in query repositories and endpoint responses:

```csharp
[IntegrationTest]
[Component("Tournaments")]
public class TournamentQueryTests : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task GetPublicDetail_MapsAllFields()
    {
        var result = await _repository.GetPublicDetail(knownTournamentId);

        await Verify(result);  // Fails if shape changes
    }
}
```

Workflow:

1. First run creates `.verified.txt` file alongside the test
2. New/removed property → test fails, creates `.received.txt`
3. Review diff and accept (`dotnet verify accept`) or fix mapping
4. Commit updated `.verified.txt`

### Integration Tests

- WebApplicationFactory for API testing
- Test containers for PostgreSQL
- Respawn for database reset between tests
- Authentication/authorization flow testing
- Mark with `[IntegrationTest]` trait

**API Integration Test Pattern**:

```csharp
[IntegrationTest]
[Component("Tournaments")]
public class TournamentEndpointTests : IClassFixture<AppFixture>, IAsyncLifetime
{
    private readonly AppFixture _fixture;

    public TournamentEndpointTests(AppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync() { }

    public async Task DisposeAsync()
    {
        await _fixture.ResetDatabaseAsync();
    }

    [Fact]
    public async Task CreateTournament_ValidRequest_ReturnsCreated()
    {
        // Arrange
        var client = _fixture.CreateAuthenticatedClient("TournamentManager");

        var request = new CreateTournamentRequest
        {
            Tournament = new TournamentInput
            {
                TournamentName = "Test Tournament",
                StartDate = DateTime.UtcNow.AddMonths(1),
                Location = "Boston, MA",
                MaxParticipants = 128
            }
        };

        // Act
        var (response, result) = await client
            .POSTAsync<CreateTournamentEndpoint, CreateTournamentRequest, TournamentResponse>(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        result.TournamentName.Should().Be("Test Tournament");
        response.Headers.Location.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateTournament_InvalidRequest_ReturnsBadRequest()
    {
        var client = _fixture.CreateAuthenticatedClient("TournamentManager");

        var request = new CreateTournamentRequest
        {
            Tournament = new TournamentInput { TournamentName = "" }  // Invalid
        };

        var (response, result) = await client
            .POSTAsync<CreateTournamentEndpoint, CreateTournamentRequest, ProblemDetails>(request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        result.Status.Should().Be(400);
        result.Title.Should().Be("Validation Error");
    }
}
```

**AppFixture**:

```csharp
public class AppFixture : WebApplicationFactory<Program>
{
    public string ConnectionString { get; private set; }

    public HttpClient CreateAuthenticatedClient(params string[] roles)
    {
        var client = CreateClient();
        var token = GenerateTestToken(roles);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task ResetDatabaseAsync()
    {
        // Use Respawn for fast database reset
    }

    private string GenerateTestToken(string[] roles)
    {
        // Test-only JWT generation with provided roles
    }
}
```

**Testing rules**:

- Use `WebApplicationFactory<Program>` via `AppFixture`
- Database cleanup after each test using Respawn
- Use `CreateAuthenticatedClient(roles)` for authenticated endpoints
- Use Fast Endpoints testing helpers for type-safe requests
- Test projects are split by concern: Domain tests, Application (handler) tests, Infrastructure tests, API integration tests

### Aspire Integration Testing

When testing with .NET Aspire, use the `Aspire.Hosting.Testing` package to spin up the full AppHost with real dependencies.

**Required setup** — prevent file descriptor exhaustion on Linux:

```csharp
// In test project
internal static class TestInitializer
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        Environment.SetEnvironmentVariable(
            "DOTNET_HOSTBUILDER__RELOADCONFIGONCHANGE",
            "false");
    }
}
```

**Fixture pattern**:

```csharp
public class AspireFixture : IAsyncLifetime
{
    private DistributedApplication? _app;
    private Respawner? _respawner;

    public HttpClient ApiClient { get; private set; } = null!;
    public string DbConnectionString { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.Neba_AppHost>();

        _app = await appHost.BuildAsync();
        await _app.StartAsync();

        // Wait for resources to be healthy
        await _app.WaitForResourceHealthyAsync("api");
        await _app.WaitForResourceHealthyAsync("postgres");

        // Get endpoints dynamically (ports are assigned at runtime)
        ApiClient = _app.CreateHttpClient("api");
        DbConnectionString = await _app.GetConnectionStringAsync("postgres")
            ?? throw new InvalidOperationException("Connection string not found");

        _respawner = await Respawner.CreateAsync(DbConnectionString, new RespawnerOptions
        {
            DbAdapter = DbAdapter.Postgres,
            TablesToIgnore = ["__EFMigrationsHistory"]
        });
    }

    public async Task ResetDatabaseAsync()
    {
        if (_respawner is not null)
        {
            await _respawner.ResetAsync(DbConnectionString);
        }
    }

    public async Task DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }
}
```

**Share fixture across tests** using xUnit collection:

```csharp
[CollectionDefinition("Aspire")]
public class AspireCollection : ICollectionFixture<AspireFixture> { }

[Collection("Aspire")]
[IntegrationTest]
[Component("Tournaments")]
public class TournamentApiTests(AspireFixture fixture)
{
    [Fact(DisplayName = "Should create tournament via API")]
    public async Task CreateTournament_ShouldSucceed()
    {
        var response = await fixture.ApiClient.PostAsJsonAsync(
            "/api/tournaments",
            new { /* request */ });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
```

**Key principles**:

- Use dynamic endpoint discovery — never hardcode ports
- Wait for health checks, not arbitrary delays
- Share fixtures via xUnit collections to avoid spinning up multiple AppHosts
- Reset database state between tests with Respawn (~50ms vs 10-30s for container recreation)

---

## Migration Strategy

### Phased Approach

1. **Website migrates first** as the priority
2. **WinForms application continues running** in parallel
3. **WinForms pushes data to new schema** during transition
4. **Entities start minimal**, enriched as app features migrate

### Data Flow

Data flows one direction during migration - from WinForms into the new system. The new schema becomes the source of truth as soon as the website goes live.

### Entity Evolution

Example: `Tournament` starts with basic public-facing fields (date, type, venue, results). Later gains full operational attributes (round formats, advancement rules, squad configurations) when that functionality moves from WinForms.

### Historical Data

- Tournaments, bowling centers, bowler stats ported from both existing website database and WinForms database
- Manual reconciliation for items like bowling center matching where data quality varies
- Bowling centers with unknown certification numbers get synthetic IDs (`HISTORICAL-{ulid}`)

---

## Observability

### Principles

Be intentional about observability from the start - don't bolt it on later. Every feature implementation should consider:

- **What needs to be traced?** - Operations that cross boundaries (HTTP calls, database queries, external APIs)
- **What metrics matter?** - Business metrics (tournaments created, scores recorded) and technical metrics (response times, error rates)
- **What should be logged?** - Decisions, failures, and context - not noise

### Implementation

**Structured Logging**:

- `ILogger<T>` everywhere
- Log at appropriate levels (Debug for development context, Information for business events, Warning for recoverable issues, Error for failures)
- Include correlation IDs and relevant entity IDs in log scopes
- Never log sensitive data (PII, credentials)

**Distributed Tracing**:

- OpenTelemetry for trace propagation
- Custom spans for significant business operations (e.g., tournament completion, stats recalculation)
- Tag spans with relevant context (tournament ID, bowler ID, operation type)

**Metrics**:

- Track business KPIs (registrations per tournament, average response times)
- Track technical health (error rates, queue depths, background job durations)
- Use counters, histograms, and gauges appropriately

### Infrastructure

- **Local Development**: .NET Aspire Dashboard (traces, logs, metrics in one place)
- **Production**: Azure Monitor (Application Insights for traces/logs, Azure Monitor Metrics)

### Design Considerations

When implementing a feature, ask:

1. How will we know if this is working correctly in production?
2. How will we debug issues without access to the user's session?
3. What business questions might stakeholders ask that telemetry could answer?
4. What's the first thing we'd look for if this feature causes an incident?

---

## Alerting

Best-effort Discord webhook notifications (`#api-logs` for unattended errors, `#manual-intervention` for data a person must fix) for high-severity, otherwise-invisible failures — the push counterpart to Observability above: an alert that finds you, rather than telemetry you have to go looking for.

### Design

- `IDiscordNotifier.NotifyAsync(DiscordAlert, CancellationToken)` posts a single embed to a configured webhook URL (`Discord:ApiLogsWebhookUrl` → `DiscordSettings`). `DiscordConfiguration.AddDiscord()` wires an `HttpClient` with a standard resilience handler (5s per-attempt timeout, 10s total timeout, 2 retries).
- `IManualInterventionNotifier` posts to a second webhook (`Discord:ManualInterventionWebhookUrl`). It is its own `ManualInterventionNotifier` class behind a second typed `HttpClient`. Unlike `DiscordNotifier` it throws when the post fails, so Hangfire retries the job and `DiscordJobFailureFilter` reports it. It also mirrors `Critical` alerts to `IDiscordNotifier`, so on-call watching `#api-logs` still sees them. Use it when an alert asks a person to fix or re-trigger something; use `IDiscordNotifier` for errors nobody needs to act on directly.
- `INewsAnnouncementNotifier` posts one embed (the article title linked to the article, plus the header image when there is one) to the public news channel (`Discord:NewsWebhookUrl`). It is not an alert: it announces news (a published article or a revealed oil pattern), and it sits on its own typed `HttpClient`. That client has a 10s timeout and **no resilience handler**, because a retry after a timeout could post the same announcement twice. It throws when the post fails. The announcement job opts out of Hangfire's automatic retry with `[NoAutomaticRetry]` for the same reason (see News announcements below).
- Embed field values go through `DiscordFieldFormatter`: `JoinIds` caps an id list at 20 ("+N more"), and `JoinLines` drops trailing lines to stay under Discord's 1024-character field limit. Send one alert per job run, not one per record — webhooks are rate limited.
- `DiscordNotifier` (not `ManualInterventionNotifier`) never throws — every non-cancellation exception (connectivity failure, non-2xx response) is logged and swallowed, so a Discord outage can never break the operation the alert is reporting.
- `DiscordAlert(Severity, Title, Body, Metadata?)` — `DiscordAlertSeverity` (`Info`/`Warning`/`Critical`) maps to an embed color (blue/yellow/red).
- Free-text alert bodies (typically an exception message) aren't PII-redacted the way `ILogger` output is (`EnableRedaction()` only wraps the logging pipeline) — `DiscordMessageRedactor` masks any embedded email address before it reaches Discord.
- Dispatched fire-and-forget (`Task.Run`) wherever the calling code path must stay fast regardless of a Discord outage (`DiscordJobFailureFilter`, `ResilientAuditDataProvider`) — safe because of `NotifyAsync`'s swallow-everything contract above.

### Alert Sources

| Source | Trigger | Severity |
| --------- | --------- | --------- |
| `GlobalExceptionHandler` | Any unhandled exception reaching the API, debounced 5 minutes per exception-type/path combo via `IFusionCache` | Critical |
| `ResilientAuditDataProvider` | Audit data provider (Azure Table Storage) insert/replace failure | Warning |
| `DiscordJobFailureFilter` | Any Hangfire job whose retries are exhausted (`IElectStateFilter`, a safety net for jobs with no other failure signal) — opt out per-method/type with `[SkipDiscordJobFailureAlert]` when the job posts its own richer alert | Warning |
| `GoogleWorkspaceEmailSender` | SMTP delivery failure | Critical |
| `Legacy.PongJob` | `/legacy/ping` health check — posts on every attempt, success or failure, as the operator's on-demand signal that the legacy bridge is connected (`[SkipDiscordJobFailureAlert]`, since it already alerts every failed attempt itself) | Info (success) / Critical (failure) |
| `CompleteSeasonSyncJob`, `CompleteTournamentSyncJob` | Legacy completion has no matching legacy/website season or tournament (`#manual-intervention`) | Critical |
| `NewTournamentSyncJob` | No unique website tournament matches a legacy tournament (`#manual-intervention`) | Critical |
| `GenerateSeasonStatsJob` | Stats generation for a tournament with no linked website tournament (`#manual-intervention`) | Critical |
| `GenerateSeasonStatsJob` | Legacy bowlers with no website bowler left out of season stats (`#manual-intervention`) | Warning |
| `SyncTournamentResultsJob` | Legacy bowlers with no website bowler left out of tournament results (`#manual-intervention`) | Warning |
| `SyncSquadScoresSyncJob` | A bowler's squad scores skipped because no website bowler matches (`#manual-intervention`) | Warning |
| `NewHallOfFameInductionSyncJob` | Induction skipped because no website bowler matches (`#manual-intervention`) | Warning |
| `SyncTournamentResultsJob` | A bowler has more than one `Stats_ResultsStats` row for a tournament — data anomaly, row skipped (`#api-logs`) | Warning |

### Testing

`IDiscordNotifier` and `IManualInterventionNotifier` are mocked (`MockBehavior.Strict`) in unit tests; alert content is asserted against a captured `DiscordAlert`, not a live webhook call.

### News announcements

A published news article is announced once in the public Discord news channel (`INewsAnnouncementNotifier`, above). The aim is **at most one post per article, ever**: a missed post is fixed by hand, a duplicate in a public channel cannot be taken back.

- **When.** `CreateArticleCommandHandler` and `EditArticleCommandHandler` call `Article.GetAnnouncementTime(now, delay)` after saving. It returns `max(now, PublishDateUtc) + delay` for a `Published`, unannounced article and `null` for a draft or an announced one. `delay` is `NewsAnnouncement:DelaySeconds` (120 in production, 10 in development). When it returns a time, the handler schedules `AnnounceArticleToDiscordJob` for it. The job carries the `PublishDateUtc` it was scheduled for, truncated to the microsecond PostgreSQL stores.
- **Jobs are never cancelled.** A moved date, a draft, or a delete leaves the old job in place. When it runs it reloads the article and exits without posting if the article is missing, a draft, has a different publish date, or has `AnnouncedAtUtc` set. Each skip is logged at Information.
- **Claim, then post.** The job sets `AnnouncedAtUtc` with one `UPDATE ... WHERE announced_at_utc IS NULL` (also re-checking status and publish date) and posts only if a row changed, so two jobs running at once produce one post. The claim is never undone. If the post fails, the article stays marked announced and nobody posts it again automatically.
- **No retries.** The job record is marked `[NoAutomaticRetry]`; `OptOutAutomaticRetryAttribute` skips Hangfire's retry for any job whose argument type carries it (a per-handler `[AutomaticRetry]` would do nothing, because every job runs through `HangfireBackgroundJobScheduler.ExecuteJobAsync`). The news `HttpClient` has no resilience handler. A failure throws, so `DiscordJobFailureFilter` posts a job-failure alert naming the job and article, and the team posts it by hand.
- **Cache.** After a successful post the job evicts the article's `neba:news:{slug}` cache tag, so staff see the new announced time on the article page. Only callers with a news permission get `AnnouncedAtUtc` in the detail response.
- **Existing articles.** The `AddArticleAnnouncedAt` migration sets `announced_at_utc = publish_date_utc` for every article already published, so none is announced retroactively.

### Oil pattern announcements

When a tournament's oil pattern reveal time passes, the same news channel gets a post that the pattern is announced (`INewsAnnouncementNotifier`, above). It follows the news rules: **at most one post per tournament, ever**. The post is one embed whose title is `The oil pattern for {Tournament Name} has been announced.`, linked to `{WebsiteSettings.BaseUrl}/tournaments/{Id}`, with the tournament's display logo (its own, else the title sponsor's) when there is one. It carries no pattern details; the website shows those once `EvictOilPatternRevealCacheJob` clears the cached tournament pages. `OilPatternAnnouncementMessage` builds the embed.

- **When.** Only `SetTournamentOilPatternCommandHandler` calls `ScheduleOilPatternAnnouncement`, after saving, next to the cache eviction job; `Tournament.RemoveOilPattern` clears the reveal time, so a pending job then posts nothing. It uses `Tournament.GetOilPatternAnnouncementTime(now, delay)`, which returns `OilPatternRevealDateTime + delay` when the reveal time is in the future and `OilPatternAnnouncedAtUtc` is unset, and `null` otherwise. `delay` is `OilPatternAnnouncement:DelaySeconds` (120 in production, 10 in development), so the page shows the pattern by the time the link is clicked. `Tournament` drops sub-microsecond ticks from the reveal time when it is set, so the time a job carries equals the stored one exactly. A save that leaves the reveal time unchanged schedules nothing, because the job from the earlier save is still pending. The accepted cost: if that pending job is ever lost, such a save does not recreate it. The job carries the reveal time it was scheduled for.
- **Jobs are never cancelled.** A moved or cleared date, or a delete, leaves the old job in place. When it runs it reloads the tournament and exits without posting if the tournament is missing, has no reveal time, has a different reveal time, has no linked `TournamentOilPattern`, or has `OilPatternAnnouncedAtUtc` set. Each skip is logged at Information. There is no catch-up post when a pattern is added later.
- **Claim, then post.** The job decides eligibility in one place, the `WHERE` of a single `UPDATE` that sets `OilPatternAnnouncedAtUtc` (`oil_pattern_announced_at_utc IS NULL`, a linked pattern, and the reveal time equal to the one the job carries), and posts only if a row changed. When no row changes, it reads the tournament once only to log why it skipped. The claim is never undone, and a failed post is not retried; `AnnounceOilPatternToDiscordJob` is `[NoAutomaticRetry]` and the failure raises the job-failure alert. Moving the date later and back, or editing after the announcement, never posts again.
- **No cache eviction.** Unlike news, no cached tournament response exposes `OilPatternAnnouncedAtUtc`, so the job does not touch the cache.
- **Existing tournaments.** The `AddTournamentOilPatternAnnouncedAt` migration sets `oil_pattern_announced_at_utc = oil_pattern_reveal_date_utc` for every tournament that has a reveal time, so none is announced retroactively.

---

## Application Auditing

Implemented via [Audit.NET](https://github.com/thepirat000/Audit.NET). Full design history and future-enhancement plans: [docs/plans/auditing.md](../plans/auditing.md).

### Guidelines

1. Audit compliance-relevant mutations, not every request — EF Core changes to domain aggregates, identity/security events, non-GET API commands, and background job outcomes. Read-only operations (GETs, queries) are never audited.
2. Every audit event carries an actor (`ICurrentUserService.ActorId`, `"anonymous"` if unauthenticated) and a correlation ID (current `Activity.TraceId`, falling back to `HttpContext.TraceIdentifier`).
3. Audit failures must never fail the operation being audited — writes go through `ResilientAuditDataProvider`, which logs and swallows data-provider exceptions rather than propagating them. After a failed save it also gives up on the second audit write after two seconds, so the caller gets the error without waiting through storage retries again. The record then stays as written before the save, with no failure summary.
4. Storage is Azure Table Storage, one table per audit source, append-only in production (write-only RBAC, no delete) — see the Phase 4 deployment checklist item in [docs/plans/auditing.md](../plans/auditing.md).
5. PII in audit payloads is scrubbed with the same Compliance taxonomy used for log redaction (`[PublicData]`/`[PersonalData]`/`[PrivateData]`, extended to `AttributeTargets.Property`) — no separate `[AuditIgnore]` convention.
   - **EF entries** are classified per column from the EF model by `AuditColumnClassification`, across `ColumnValues`, `Changes` and `PrimaryKey`. A personal value is masked and a private one becomes `[redacted]`, as does a column that matches no property. A classification on an owned or complex property covers every column under it. A failed save records exception type names, the PostgreSQL error code and the constraint name, never message text.
   - **API request and response bodies** are scrubbed by `AuditPayloadScrubber`: private properties are left out and personal values masked.
   - A new entity or field needs the inventory snapshot approved (`AuditClassificationInventoryTests`). A new owned type of an audited entity must also be added to the audited type lists in `AuditingConfiguration`.
6. Security/identity audit events are isolated to their own table (`SecurityAuditEvents`), independent of application-data events, so they can have distinct RBAC/retention.
7. Background job audit records outcome only (job id, type/method, success/failure, timing) — never serialized job arguments or results (`ExcludeArguments()`).
8. Prefer the library's native integration points (`AuditSaveChangesInterceptor` for EF Core, `Audit.WebApi` middleware for API requests, `Audit.Hangfire`'s job filter) over hand-rolled equivalents.
9. Each audit source gets its own `AzureTableDataProvider`/table rather than a shared schema — revisit a unifying envelope only if cross-table querying becomes painful.

### Audit Sources

| Source | Mechanism | Table |
| --------- | --------- | --------- |
| EF Core (`AppDbContext`) | `AuditSaveChangesInterceptor` via `.AddInterceptors(...)` | `EFAuditEvents` |
| EF Core (`SecurityDbContext`) | Same interceptor, routed via `SecurityAuditDataProviderRouter` | `SecurityAuditEvents` |
| API requests | `Audit.WebApi`'s `UseAuditMiddleware(...)`, non-GET only | `EFAuditEvents` |
| Background jobs | `Audit.Hangfire`'s `AddAuditJobExecutionFilter(...)` | `JobAuditEvents` |

Configuration lives in `src/Neba.Api/Auditing/AuditingConfiguration.cs` (`AddAuditing()`, wired before `AddDatabase()` in `InfrastructureConfiguration.AddInfrastructure()`).

On `AppDbContext`, register `UseExceptionProcessor()` after the audit interceptor. The processor throws from `SaveChangesFailed`, so an interceptor registered after it never learns that a save failed.

### Future Enhancements

Not yet implemented — see [docs/plans/auditing.md](../plans/auditing.md) for brief implementation plans:

- **SignalR** — audit hub method invocations that mutate state, via an `IHubFilter`, once any SignalR hub is introduced.
- **Outbound HTTP clients** (e.g. Challonge bracket API) — audit outbound mutating calls via a `DelegatingHandler`, once any outbound third-party HTTP integration is introduced.

---

## Coding Standards

Coding standards are defined in `.editorconfig` at the repository root. All code must conform to these rules.

Agents should:

- Follow the `.editorconfig` settings
- Run code cleanup / formatting before presenting code
- Not override or ignore analyzer warnings without explicit approval

---

## Backlog

---

## Libraries & Packages

| Purpose | Library |
| --------- | --------- |
| Result Pattern | ErrorOr |
| Validation | FluentValidation (via Fast Endpoints) |
| API Framework | Fast Endpoints |
| API Documentation | Scalar |
| Background Jobs | Hangfire |
| Snapshot Testing | Verify |
| Architecture Testing | ArchUnitNET |
| Unit Testing | xUnit, Moq, Shouldly |
| Test Data Generation | Bogus |
| Database Reset (Tests) | Respawn |
| Test Containers | Testcontainers |
| HTTP Client | Refit |
| Application Auditing | Audit.NET (`Audit.EntityFramework.Core`, `Audit.WebApi`, `Audit.Hangfire`, `Audit.NET.AzureStorageTables`) |
