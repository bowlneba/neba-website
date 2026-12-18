---
name: cache-descriptor
description: Add a cache descriptor to CacheDescriptors.cs for an ICachedQuery and generate the corresponding query tests. Usage: /cache-descriptor <QueryFile>
---

Add a `CacheDescriptors` entry for the given `ICachedQuery` implementation and generate tests that verify the cache key, tags, and expiry.

## Arguments

- **QueryFile** — path or name of the query file (e.g. `GetArticleQuery.cs` or the full path). If omitted, ask the user which query to process.

## Steps

### 1. Read the query file

Read the query file the user specified. Extract:

- **Feature name** — the enclosing folder name (e.g. `News`, `Sponsors`, `Bowlers`)
- **Operation name** — the query class name minus `Query` (e.g. `GetArticle`, `ListActiveSponsors`)
- **Response type** — the generic arg to `ICachedQuery<T>`
- **Parameters** — any properties on the query that feed into the cache key (e.g. `Slug`, `Page` + `PageSize`, a strongly-typed ID)
- **Whether `Cache` and `Expiry` are already implemented** — check if the query already has a body for these properties

### 2. Read CacheDescriptors.cs

Read `src/Neba.Api/Caching/CacheDescriptors.cs`.

Check whether the corresponding nested class (e.g. `News`) and method/property (e.g. `GetArticle(...)`) already exist.

### 3. Design the cache descriptor

Choose the correct shape based on query parameters:

**No parameters** (e.g. `ListBowlingCenters`):
```
Key:  "neba:{category}:{operation}"   → e.g. "neba:bowling-centers:list"
Tags: ["neba", "neba:{category}"]
Shape: static property (not a method)
```

**Single strongly-typed ID** (e.g. `GetBowlerTitles`, `GetSeasonStats`):
```
Key:  $"neba:{category}:{id}:{operation}"   → e.g. $"neba:bowlers:{bowlerId}:titles"
Tags: ["neba", "neba:{category}", $"neba:{category}:{id}"]
Shape: static method taking the ID type
```

**Single string slug** (e.g. `GetSponsorDetail`):
```
Key:  $"neba:{category}:{slug}:{operation}"  → e.g. $"neba:sponsors:{slug}:detail"
Tags: ["neba", "neba:{category}", $"neba:{category}:{slug}"]
Shape: static method taking string
```

**Multiple scalars** (e.g. `ListArticles`):
```
Key:  $"neba:{category}:{operation}:page:{page}:size:{pageSize}"
Tags: ["neba", "neba:{category}", "neba:{category}:{operation}"]
Shape: static method taking all scalar params
```

Convert the feature/operation names to `kebab-case` for keys and tags (e.g. `HallOfFame` → `hall-of-fame`, `GetArticle` → `article` or a meaningful segment). Keep key segments short and meaningful — drop the verb ("Get", "List") from the key when the URL segment already implies it (e.g. `get-article` → `article`). Ask the user if the naming is ambiguous.

### 4. Add the descriptor to CacheDescriptors.cs

If the nested class for the feature does not exist, add a new `public static class` inside `CacheDescriptors` following the existing alphabetical-ish ordering. Use the existing XML doc summary pattern.

Add the method or property. Follow the exact style of existing entries:

```csharp
/// <summary>
/// Returns a cache descriptor for [description].
/// </summary>
/// <param name="...">...</param>  ← include only if method takes parameters
/// <returns>
/// A cache descriptor for [short description].
/// </returns>  ← include only if method takes parameters
public static CacheDescriptor [Name]([params])
    => new()
    {
        Key = $"...",
        Tags = [...]
    };
```

Static properties (no params) use `public static CacheDescriptor Name => new() { ... };` — no `<param>` or `<returns>` tags.

### 5. Update the query's Cache and Expiry properties

If `Cache` or `Expiry` are missing or have placeholder bodies, fill them in:

```csharp
public CacheDescriptor Cache
    => CacheDescriptors.[FeatureClass].[Method]([query params]);

public TimeSpan Expiry
    => TimeSpan.FromDays(7); // choose a sensible default — ask the user if uncertain
```

Sensible expiry defaults by query shape:
- Long-lived, rarely changing data (hall of fame, bowler records): `TimeSpan.FromDays(7)` or `TimeSpan.FromDays(30)`
- Season/tournament data: `TimeSpan.FromDays(7)`
- Sponsor/content data: `TimeSpan.FromDays(30)`
- Paginated news/activity feeds: `TimeSpan.FromMinutes(45)`
- If unsure, ask the user before proceeding.

### 6. Locate or create the query test file

Test file path convention:
```
tests/Neba.Api.Tests/Features/{Feature}/{OperationFolder}/{QueryClassName}Tests.cs
```

If the file already exists, read it and add only the missing tests. If it does not exist, create it.

Use the `[Component]` name that matches the feature folder name (e.g. `"News"`, `"Sponsors"`, `"BowlingCenters"`).

### 7. Write the query tests

Generate tests using the patterns below. Choose the right template based on descriptor shape. All tests must follow the project testing standards:

- `[UnitTest]` + `[Component("...")]` on the class
- `[Fact(DisplayName = "...")]` on each test
- Explicit `// Arrange`, `// Act`, `// Assert` AAA sections
- **Shouldly** for assertions only

---

#### Template A — No parameters (static property descriptor)

```csharp
[UnitTest]
[Component("{Feature}")]
public sealed class {Query}Tests
{
    [Fact(DisplayName = "Expiry should be {N} days")]
    public void Expiry_ShouldBeNDays()
    {
        // Act
        var query = new {Query}();

        // Assert
        query.Expiry.ShouldBe(TimeSpan.FromDays(N));
    }

    [Fact(DisplayName = "Cache key should be {expectedKey}")]
    public void Cache_Key_ShouldBeExpectedValue()
    {
        // Act
        var query = new {Query}();

        // Assert
        query.Cache.Key.ShouldBe("{expectedKey}");
    }

    [Fact(DisplayName = "Cache tags should contain neba:{category}")]
    public void Cache_Tags_ShouldContainCategoryTag()
    {
        // Act
        var query = new {Query}();

        // Assert
        query.Cache.Tags.ShouldContain("neba:{category}");
    }

    [Fact(DisplayName = "Cache tags should contain neba")]
    public void Cache_Tags_ShouldContainNebaTag()
    {
        // Act
        var query = new {Query}();

        // Assert
        query.Cache.Tags.ShouldContain("neba");
    }

    [Fact(DisplayName = "Cache tags should contain exactly {N} tags")]
    public void Cache_Tags_ShouldContainExactlyNTags()
    {
        // Act
        var query = new {Query}();

        // Assert
        query.Cache.Tags.Count.ShouldBe(N);
    }
}
```

---

#### Template B — Single strongly-typed ID

Follow the `GetBowlerTitlesQueryTests` pattern:

1. One test asserting the key format using a known ID (`new XxxId("01000000000000000000000001")`)
2. One test asserting uniqueness between two different IDs
3. One test per tag (`neba`, `neba:{category}`, `neba:{category}:{id}`) — each in its own `[Fact]`
4. One test asserting exact tag count
5. One test asserting `query.Cache.Key` equals the formatted key (with a specific ID)
6. One test asserting `query.Expiry` equals the chosen duration

Also add CacheDescriptors tests (testing the descriptor factory directly, separate from the query):

```csharp
[Fact(DisplayName = "{Method} cache key should follow expected format")]
[Fact(DisplayName = "{Method} cache key should be specific to the {id}")]
[Fact(DisplayName = "{Method} cache tags should contain neba")]
[Fact(DisplayName = "{Method} cache tags should contain neba:{category}")]
[Fact(DisplayName = "{Method} cache tags should contain {id}-specific tag")]
[Fact(DisplayName = "{Method} cache tags should contain exactly N tags")]
```

Check if there is already a `CacheDescriptors` test file at:
`tests/Neba.Api.Tests/Features/{Feature}/...` — if so, add to it; otherwise add the descriptor tests to the query test file (clearly separated with a comment banner).

---

#### Template C — Single string parameter (slug)

Follow the `GetSponsorDetailQueryTests` pattern:

1. `Expiry_ShouldBe...` — one test
2. `Cache_Key_ShouldFollowExpectedFormat` — `[Theory]` with 2-3 `[InlineData]` slug strings
3. `Cache_Tags_ShouldIncludeExpectedTags` — `[Theory]` asserting `neba`, `neba:{category}`, and `neba:{category}:{slug}` in one test
4. `Cache_Tags_ShouldContainExactlyNTags` — one test
5. `Cache_Key_ShouldBeSpecificToSlug` — one test asserting two different slugs produce different keys

---

#### Template D — Multiple scalar parameters (pagination, etc.)

Follow the `ListArticlesQueryTests` pattern:

1. `Expiry_ShouldBe...` — one test
2. `Cache_Key_ShouldEmbedParams` — `[Theory]` with 2-3 `[InlineData]` covering different combinations
3. One `[Fact]` per tag, each in isolation
4. `Cache_Tags_ShouldContainExactlyNTags` — one test
5. One `[Fact]` per varying dimension asserting distinct keys (e.g. different page, different page size)

---

### 8. Report

After making all changes, print a brief summary:

- Which `CacheDescriptors` entry was added
- Which query properties were updated
- Which test file was created or updated (and how many tests were added)
- The key format and expiry chosen

## Rules

- Never modify the key format or expiry without agreement — if unsure, ask before writing.
- Never invent a new tag hierarchy shape — follow the existing `["neba", "neba:{category}", "neba:{category}:{id}"]` pattern exactly.
- Descriptor method naming: use the operation noun (not the query type name). E.g. for `GetArticleQuery`, the method is `Article(...)` or `GetArticle(...)` — prefer the noun that matches the URL resource segment.
- The `CacheDescriptors` nested class name must match the feature folder name exactly (e.g. `News`, `Sponsors`, `Bowlers`) — check existing entries before adding a new class.
- Test assertions use Shouldly only. No FluentAssertions.
- All tests need `[UnitTest]` + `[Component]` traits and explicit AAA comments.
- Do not add tests for things already tested — read the file first.
- If the response depends on who is asking (a permission or being signed in), put a scope in the key, as the sponsor, news and tournament entries in `CacheDescriptors.cs` do (`:scope:{...}`). Without it, a manager's view can be served to the public.
