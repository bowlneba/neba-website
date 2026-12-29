# Tournament artifacts (#313)

Keep files that belong to one tournament, show the public ones on the tournament's page, and manage them in the Tournament Portal. This is the groundwork for the tickets that will make reports (#316 to #320).

## Implementing this plan

### Read first

In this order: this section; **Decisions locked in during scoping** (including **Screen flow**); **Commit plan**; then only the sections your commit needs, from the map below. The file is about 1,400 lines. Do not read it all.

Ticket: #313. Branch: `313-feature-tournament-artifacts`, cut from `release/v1.6.0`, which is also the pull request's base. `Directory.Build.props` is already at 1.6.0.

### When two parts disagree

Decisions, then the mockup for layout, then the code drafts, then the ticket and docs. The ticket's "kind", report replacement and feature flag are superseded. Where the plan and the repository disagree on a name, the repository wins: fix the plan.

### State of the drafts

- No code was compiled or run. Names were read from the repository, not all checked one by one.
- Route handlers, validators and summaries given as prose or a table follow the named neighbouring file.
- The website cannot build against a route until its Refit method exists (commits 5 to 7).
- Unchecked, and where it surfaces: the `Tournament.Squads` projection (6); Razor accepting the interpolated delete message (10); the website file route sending the sign-in token for an anonymous-capable request (8, check in the browser at 10); the sticky right column on a short screen (12); the public rate limit under website relaying (8).

### For each commit

1. Read the commit's entry and its sections.
2. Make the changes yourself, in this session.
3. `dotnet build`, then only that area's tests. Show failures, not whole logs.
   - API: `dotnet test --filter-trait "Component=Tournaments"`
   - Website: `dotnet test --project tests/Neba.Website.Tests --filter-class "*Artifact*"`, plus the classes you touched
   - E2E: `npm run test:e2e`, naming the spec
4. Fix failures. If the code drifted from the plan, update the plan.
5. Stage files by name, commit with the entry's subject, end the message with the session's attribution line, and tick the box.

Run the full suite once, at the end.

### Do not

- Spawn subagents to build it.
- Add a feature flag, a report type or "kind", replace-on-remake, or any report generation.
- Add a single-artifact GET, paging, or a replace-the-file action.
- Put artifacts in the public blob container.
- Rename the Fines dialogs.

### Before specific commits

- **3:** the migration needs a local database (skill `add-ef-migration`; `aspire start`). Order the columns by hand.
- **14:** help page screenshots need the app running.
- No secret, licence or Software change is needed. The management software was not reviewed because nothing here touches it.

### Commit to section map

| Commit | Sections |
| --- | --- |
| 1 | Commit plan |
| 2 | Phase 1: Permissions, Docs |
| 3 | Phase 1: Contracts (values only), Domain, Database, Tests, Docs |
| 4 | Phase 1: Delete tournament, Tests |
| 5 | Phase 1: Contracts, Shared by the use cases, Use cases (List, Download), Tests |
| 6 | Phase 1: Contracts, Shared by the use cases, Use cases (Upload, Add), Tests |
| 7 | Phase 1: Contracts, Use cases (Edit, Delete), Tests |
| 8 | Phase 2: Shared text, File route, Tests |
| 9 | Phase 2: Sidebar and area (`TournamentArea` and the sidebar only) |
| 10 | Phase 2: Sidebar and area (the area), Portal page, Form, Tests |
| 11 | Phase 2: Tests (E2E row) |
| 12 | Phase 2: Public tournament page, Tests |
| 13 | Phase 2: Tests (E2E row) |
| 14 | Phase 2: Docs and release; Phase 1: Docs |
| 15 | none |

### Mockups

In `docs/plans/mockups/tournament-artifacts/`. Build from these:

- `portal-option-2.html`: the portal page (commit 10).
- `form.html`: the dialog (commit 10). Two differences, on purpose: Save is off only while a file uploads, and a missing file or name shows a message; squad choices read as they do in the Fines dialog.
- `public-option-2-rail.html`: the public **Files** section (commit 12).

The other files are options that were not chosen.

### Progress

- [x] 1. Add the tournament artifacts plan
- [x] 2. Add the tournament artifact permissions
- [x] 3. Add the tournament artifact type and table
- [x] 4. Delete a tournament's artifacts with it
- [x] 5. List and download tournament artifacts
- [x] 6. Upload and add tournament artifacts
- [x] 7. Edit and delete tournament artifacts
- [x] 8. Serve artifact files from the website
- [x] 9. Let a portal area sit outside the groups
- [x] 10. Add the Artifacts page to the Tournament Portal
- [x] 11. Add artifact routes to the e2e mock API
- [x] 12. Show public files on the tournament page
- [x] 13. Add the tournament artifacts e2e spec
- [x] 14. Document tournament artifacts
- [x] 15. Run dotnet format

## Decisions locked in during scoping

All dated 2026-12-29, from the product owner.

### The concept

- A **Tournament Artifact** is its own concept: a file that belongs to one tournament, with a name, a category and an audience. The **Stored File** only says where the bytes are. This answers the ticket's open question. Add the term to `docs/ubiquitous-language.md`.
- Fields: tournament, name, category, audience, file, optional squad, who added it and when.
- The ticket's "title" and "display name" are one field, `Name`.
- **Category** is a SmartEnum: Results, Financial, USBC. More can be added later. It *supersedes* the ticket's "kind".
- **Audience** is Public or Staff only.
- **Squad** is optional and is not shown as a filter or grouping yet.
- To change the file itself, staff delete the artifact and upload again.

### Scope

- In: storage, API routes, the Tournament Portal page (list, upload, edit, delete), and the public files section on the tournament's page.
- Out: making reports, a report type, and replace-on-remake. These *supersede* the ticket's "A tournament has at most one current artifact of each of these kinds" and its "Done when" line on making a report again. The report tickets add them.
- An upload never replaces or blocks another file, even when the two look like the same report.

### No feature flag

- The portal page and the public section ship without a flag. This *supersedes* the ticket's "Behind a feature flag until ready, as all of #305." Permissions gate the portal, and the public section stays hidden until someone uploads a public file.

### Storage

- Every artifact, public ones too, lives in the private blob container (`bowlneba-private`). The API serves the bytes, and the website relays them. Changing the audience is one database change; no blob moves. Logos and article attachments stay in the public container.

**Permissions** (new)

| Permission | Allows | Roles |
| --- | --- | --- |
| `Tournaments.ViewArtifacts` | open the portal page, see and download staff-only files | Admin, Webmaster, Manager, Tournament Director |
| `Tournaments.UploadArtifacts` | add a file | same |
| `Tournaments.EditArtifacts` | change name, category, audience, squad | same |
| `Tournaments.DeleteArtifacts` | remove a file | same |

A holder of `ViewArtifacts` sees every staff-only file, whatever its category. This *supersedes* the ticket's "permission for that kind".

### Quality targets

- Security: a staff-only file is never reachable without sign-in and `ViewArtifacts`. An unauthorized request gets 404.
- Speed: a handful of files per tournament, so no paging. The list is cached.
- Concurrency: last write wins.
- Storage outage: pages load; only the download fails.
- Retention: kept until deleted, or until the tournament is deleted.

### Screen flow

1. **Artifacts** is its own link in the Tournament Portal sidebar, not inside a group. The page lists the tournament's artifacts newest first: name, category, audience, squad, who added it and when. The name opens the file (PDF and images in a new tab; Word and Excel download). Upload, Edit and Delete each show only with their permission. An empty list says so and offers Upload.
2. **Upload:** file, name, category, audience, optional squad. Audience starts as Staff only. Saving returns to the list.
3. **Edit:** the same fields without the file.
4. **Delete:** confirm, then remove the artifact and its file.
5. **Public tournament page:** a **Files** section with public artifacts only, grouped by category, newest first in each, as tiles. It is the last thing in the page's right column, so last on the page below 1100px, and collapses from its heading (starts open). No public files, no section. No edit controls.

### API details

- No single-artifact GET: the list carries every field. This *supersedes* the ticket's example route `GET /tournaments/{id}/artifacts/{artifactId}`.
- Upload is two steps (stage, then add), as article attachments are, so an abandoned upload is cleaned up by the existing job.
- Defaults taken, to correct if wrong: 25 MB file limit; `AddedBy` is the caller's email (`CallerDisplayName`), returned only to `ViewArtifacts` holders.

## Phase 1: API

Paths are under `src/`. Endpoints, validators and summaries follow the fines use cases (`Neba.Api/Features/Fines/`); add the `using` lines and XML comments as those files do.

### Contracts (`Neba.Api.Contracts/Tournaments/`)

`TournamentArtifacts/TournamentArtifactValues.cs`

```csharp
public static class TournamentArtifactLimits
{
    public const int MaxNameLength = 200;
    public const long MaxFileBytes = 25 * 1024 * 1024;
}

/// <summary>Values sent on commands. The names match ArtifactCategory.</summary>
public static class ArtifactCategoryValues
{
    public const int Results = 1;
    public const int Financial = 2;
    public const int Usbc = 3;
}

public static class ArtifactAudienceValues
{
    public const int Public = 1;
    public const int StaffOnly = 2;
}

/// <summary>Names returned on GETs.</summary>
public static class ArtifactCategoryNames
{
    public const string Results = "Results";
    public const string Financial = "Financial";
    public const string Usbc = "USBC";
}

public static class ArtifactAudienceNames
{
    public const string Public = "Public";
    public const string StaffOnly = "StaffOnly";
}
```

`TournamentArtifacts/` also holds these records, one file each:

```csharp
/// <summary>A staged file, as Add takes it.</summary>
public sealed record TournamentArtifactFile
{
    public required string Container { get; init; }
    public required string Path { get; init; }
    public required string ContentType { get; init; }
    public required long SizeInBytes { get; init; }
}

public sealed record UploadTournamentArtifactFileRequest
{
    public required IFormFile File { get; init; }
}

public sealed record TournamentArtifactInput
{
    public required string Name { get; init; }
    public required int Category { get; init; }
    public required int Audience { get; init; }
    public string? SquadId { get; init; }
}

public sealed record AddTournamentArtifactRequest
{
    public required string TournamentId { get; init; }
    public required TournamentArtifactInput Artifact { get; init; }
    public required TournamentArtifactFile File { get; init; }
}

public sealed record AddedTournamentArtifactResponse
{
    public required string Id { get; init; }
}

public sealed record EditTournamentArtifactRequest
{
    public required string TournamentId { get; init; }
    public required string ArtifactId { get; init; }
    public required TournamentArtifactInput Artifact { get; init; }
}

public sealed record TournamentArtifactResponse
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }      // SmartEnum name
    public required string Audience { get; init; }      // SmartEnum name
    public required string ContentType { get; init; }
    public required long SizeInBytes { get; init; }
    public string? SquadId { get; init; }
    public required DateTimeOffset AddedAtUtc { get; init; }
    [PersonalData]
    public string? AddedBy { get; init; }               // null without ViewArtifacts
}
```

`TournamentArtifacts/ITournamentArtifactsApi.cs` (new). Its own interface, not `ITournamentsApi`, because the website's default client retries POSTs and gives up after about 10 seconds: a large file would fail, and a resent Add could save one blob twice.

```csharp
public interface ITournamentArtifactsApi
{
[Multipart]
[Post("/tournaments/artifacts/files")]
Task<IApiResponse<UploadedFileResponse>> UploadTournamentArtifactFileAsync(
    [AliasAs("File")] StreamPart file, CancellationToken cancellationToken = default);

[Post("/tournaments/{tournamentId}/artifacts")]
Task<IApiResponse<AddedTournamentArtifactResponse>> AddTournamentArtifactAsync(
    string tournamentId, [Body] AddTournamentArtifactRequest request, CancellationToken cancellationToken = default);

[Get("/tournaments/{tournamentId}/artifacts")]
Task<IApiResponse<CollectionResponse<TournamentArtifactResponse>>> ListTournamentArtifactsAsync(
    string tournamentId, CancellationToken cancellationToken = default);

[Get("/tournaments/{tournamentId}/artifacts/{artifactId}/file")]
Task<IApiResponse<HttpContent>> DownloadTournamentArtifactAsync(
    string tournamentId, string artifactId, CancellationToken cancellationToken = default);

[Put("/tournaments/{tournamentId}/artifacts/{artifactId}")]
Task<IApiResponse> EditTournamentArtifactAsync(
    string tournamentId, string artifactId, [Body] EditTournamentArtifactRequest request, CancellationToken cancellationToken = default);

[Delete("/tournaments/{tournamentId}/artifacts/{artifactId}")]
Task<IApiResponse> DeleteTournamentArtifactAsync(
    string tournamentId, string artifactId, CancellationToken cancellationToken = default);
}
```

`Neba.Website.Server/Services/ApiServicesConfiguration.cs` (commit 5, with the interface):

```csharp
services.RegisterApiEndpoint<ITournamentArtifactsApi>(resilience: options =>
{
    // Files up to 25 MB go through this client.
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(100);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(110);
    // Circuit breaker sampling duration must be at least double the attempt timeout.
    options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(200);
    // A resent add could save the same uploaded file twice.
    DisableUnsafeRetries(options);
});
```

### Permissions

`Neba.Api.Contracts/Security/Permission.cs`, in the tournaments region, each with a `<summary>` naming the four roles:

```csharp
public static readonly Permissions ViewTournamentArtifacts = new("Tournaments.ViewArtifacts", "View Tournament Artifacts");
public static readonly Permissions UploadTournamentArtifacts = new("Tournaments.UploadArtifacts", "Upload Tournament Artifacts");
public static readonly Permissions EditTournamentArtifacts = new("Tournaments.EditArtifacts", "Edit Tournament Artifacts");
public static readonly Permissions DeleteTournamentArtifacts = new("Tournaments.DeleteArtifacts", "Delete Tournament Artifacts");
```

`Neba.Api/Security/Infrastructure/SecurityRoleSeeder.cs`: add all four to the Webmaster, Manager and Tournament Director lists. Do not add them to `TournamentManagementPermissions`. Update any test that lists every permission.

### Domain (`Neba.Api/Features/Tournaments/Domain/`)

```csharp
[StronglyTypedId("ulid-full")]
public readonly partial struct TournamentArtifactId;

public sealed class ArtifactCategory : SmartEnum<ArtifactCategory>
{
    public static readonly ArtifactCategory Results = new(ArtifactCategoryNames.Results, ArtifactCategoryValues.Results);
    public static readonly ArtifactCategory Financial = new(ArtifactCategoryNames.Financial, ArtifactCategoryValues.Financial);
    public static readonly ArtifactCategory Usbc = new(ArtifactCategoryNames.Usbc, ArtifactCategoryValues.Usbc);

    private ArtifactCategory(string name, int value) : base(name, value) { }
}

public sealed class ArtifactAudience : SmartEnum<ArtifactAudience>
{
    public static readonly ArtifactAudience Public = new(ArtifactAudienceNames.Public, ArtifactAudienceValues.Public);
    public static readonly ArtifactAudience StaffOnly = new(ArtifactAudienceNames.StaffOnly, ArtifactAudienceValues.StaffOnly);

    private ArtifactAudience(string name, int value) : base(name, value) { }
}

/// <summary>A file that belongs to one tournament.</summary>
public sealed class TournamentArtifact : AggregateRoot
{
    private TournamentArtifact() { }

    public TournamentArtifactId Id { get; private init; }
    public TournamentId TournamentId { get; private init; }
    public SquadId? SquadId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public ArtifactCategory Category { get; private set; } = null!;
    public ArtifactAudience Audience { get; private set; } = null!;
    public StoredFile File { get; private init; } = null!;

    [PersonalData]
    public string AddedBy { get; private init; } = string.Empty;
    public DateTimeOffset AddedAtUtc { get; private init; }

    public static ErrorOr<TournamentArtifact> Create(
        TournamentId tournamentId,
        TournamentArtifactDetails details,
        StoredFile file,
        IReadOnlyCollection<SquadId> tournamentSquadIds,
        string addedBy,
        DateTimeOffset addedAtUtc)
    {
        var artifact = new TournamentArtifact
        {
            Id = TournamentArtifactId.New(),
            TournamentId = tournamentId,
            File = file,
            AddedBy = addedBy,
            AddedAtUtc = addedAtUtc
        };

        var updated = artifact.Update(details, tournamentSquadIds);

        return updated.IsError ? updated.Errors : artifact;
    }

    public ErrorOr<Updated> Update(TournamentArtifactDetails details, IReadOnlyCollection<SquadId> tournamentSquadIds)
    {
        var name = details.Name.Trim();

        if (name.Length == 0)
        {
            return TournamentArtifactErrors.NameRequired;
        }

        if (name.Length > TournamentArtifactLimits.MaxNameLength)
        {
            return TournamentArtifactErrors.NameTooLong;
        }

        if (details.SquadId is { } squadId && !tournamentSquadIds.Contains(squadId))
        {
            return TournamentArtifactErrors.SquadNotInTournament;
        }

        Name = name;
        Category = details.Category;
        Audience = details.Audience;
        SquadId = details.SquadId;

        return Result.Updated;
    }
}

public sealed record TournamentArtifactDetails
{
    public required string Name { get; init; }
    public required ArtifactCategory Category { get; init; }
    public required ArtifactAudience Audience { get; init; }
    public SquadId? SquadId { get; init; }
}

internal static class TournamentArtifactErrors
{
    public static Error NameRequired => Error.Validation("TournamentArtifact.NameRequired", "A name is required.");
    public static Error NameTooLong => Error.Validation("TournamentArtifact.NameTooLong",
        $"A name can have {TournamentArtifactLimits.MaxNameLength} characters at most.");
    public static Error SquadNotInTournament => Error.Validation("TournamentArtifact.SquadNotInTournament",
        "That squad is not part of this tournament.");
    public static Error FileNotUploaded => Error.Validation("TournamentArtifact.FileNotUploaded",
        "Upload the file again.");
    public static Error TournamentNotFound(TournamentId id) => Error.NotFound("TournamentArtifact.TournamentNotFound",
        $"Tournament {id} was not found.");
    public static Error NotFound(TournamentArtifactId id) => Error.NotFound("TournamentArtifact.NotFound",
        $"Artifact {id} was not found.");
}
```

### Database

`Neba.Api/Database/Configurations/TournamentArtifactConfiguration.cs`

```csharp
internal sealed class TournamentArtifactConfiguration : IEntityTypeConfiguration<TournamentArtifact>
{
    public void Configure(EntityTypeBuilder<TournamentArtifact> builder)
    {
        builder.ToTable("tournament_artifacts", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_tournament_artifacts_category_known", "category IN (1, 2, 3)");
            table.HasCheckConstraint("ck_tournament_artifacts_audience_known", "audience IN (1, 2)");
        });

        builder.ConfigureShadowId();
        builder.Property(artifact => artifact.Id).IsUlid();
        builder.HasAlternateKey(artifact => artifact.Id);

        builder.Property(artifact => artifact.TournamentId).IsUlid("tournament_id").IsRequired();
        builder.Property(artifact => artifact.SquadId).HasColumnName("squad_id").HasMaxLength(26).IsFixedLength();
        builder.Property(artifact => artifact.Name).HasMaxLength(TournamentArtifactLimits.MaxNameLength).IsRequired();
        builder.Property(artifact => artifact.Category).HasColumnName("category").IsRequired();
        builder.Property(artifact => artifact.Audience).HasColumnName("audience").IsRequired();
        builder.HasStoredFile(artifact => artifact.File);
        builder.Property(artifact => artifact.AddedBy).HasMaxLength(256).IsRequired();
        builder.Property(artifact => artifact.AddedAtUtc).IsRequired();

        builder.HasOne<Tournament>().WithMany()
            .HasForeignKey(artifact => artifact.TournamentId).HasPrincipalKey(tournament => tournament.Id)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Squad>().WithMany()
            .HasForeignKey(artifact => artifact.SquadId).HasPrincipalKey(squad => squad.Id)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
```

`AppDbContext`: `public DbSet<TournamentArtifact> TournamentArtifacts => Set<TournamentArtifact>();` in the style of the sets around it. In `ConfigureConventions`, register the ID's converter, as the other typed IDs do (the SmartEnums need nothing):

```csharp
configurationBuilder.Properties<TournamentArtifactId>()
    .HaveConversion<UlidTypedIdConverter<TournamentArtifactId>>();
```

**Audit.** Add `typeof(TournamentArtifact)` to `AppDbContextAuditedTypes` in `Neba.Api/Auditing/AuditingConfiguration.cs`, so adding, changing and deleting a file leaves a record. Then update `tests/Neba.Api.Tests/Auditing/AuditClassificationInventoryTests.Inventory_ShouldMatchApprovedClassifications.verified.txt`: check the new lines, with `added_by` as Personal.

Migration `AddTournamentArtifacts` (skill `add-ef-migration`). Hand-order the columns: id, domain_id, tournament_id, squad_id, name, category, audience, the four `file_` columns, added_by, added_at_utc.

### Shared by the use cases (`Neba.Api/Features/Tournaments/`)

```csharp
internal static class TournamentArtifactFiles
{
    public const string Container = "bowlneba-private";
    public const string Folder = "tournaments/artifacts";

    public static readonly IReadOnlySet<string> AllowedContentTypes = new HashSet<string>
    {
        MediaTypeNames.Application.Pdf,
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        MediaTypeNames.Image.Jpeg,
        MediaTypeNames.Image.Png,
        MediaTypeNames.Image.Webp,
        MediaTypeNames.Image.Gif
    };

    /// <summary>
    /// The download's extension, from the stored content type. Never from the uploaded file name, which could
    /// name a web page or a program.
    /// </summary>
    public static string ExtensionFor(string contentType)
        => contentType switch
        {
            MediaTypeNames.Application.Pdf => ".pdf",
            "application/msword" => ".doc",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => ".docx",
            "application/vnd.ms-excel" => ".xls",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" => ".xlsx",
            MediaTypeNames.Image.Jpeg => ".jpg",
            MediaTypeNames.Image.Png => ".png",
            MediaTypeNames.Image.Webp => ".webp",
            MediaTypeNames.Image.Gif => ".gif",
            _ => string.Empty
        };

    /// <summary>True for a file the artifact upload staged, of an allowed type.</summary>
    public static bool IsArtifactUpload(StoredFile file)
        => file.Container == Container
            && file.Path.StartsWith($"uploads/{Folder}/", StringComparison.Ordinal)
            && AllowedContentTypes.Contains(file.ContentType);
}
```

Why this check matters: the website serves these files from its own address, and Add takes the file details from the caller. Without it, a holder of `UploadArtifacts` could attach a file that sits in the public container, or one that runs as a web page.

- `TournamentArtifactInputValidator : AbstractValidator<TournamentArtifactInput>`: `Name` not empty and within the limit; `Category` and `Audience` are known SmartEnum values; `SquadId` is a ULID when present. Error codes `TournamentArtifactInput.{Property}Invalid` or `...Required`.
- `TournamentArtifactRequestRules` (new): the validators use `IsUlid(label, codePrefix)`. The existing copies sit in `Features/Fines` and `Features/Series`, which `FeatureBoundaryTests` forbids Tournaments from using, so copy the `IsUlid` block of `FineRequestRules` into this class (it calls `BowlerIdFormat.IsUlid`).
- `TournamentArtifactResultSender`: the same shape as `FineResultSender` (404, 409, else 422).
- `TournamentArtifactInput.ToDetails()` mapping in `TournamentArtifactInputMapper`.
- `CacheDescriptors.Tournaments` (add):

```csharp
public static CacheDescriptor Artifacts(TournamentId id)
    => new()
    {
        Key = $"{Tag}:{id}:artifacts",
        Tags = ["neba", Tag, $"{Tag}:{id}"]
    };
```

Every write clears it with `cache.RemoveByTagAsync($"neba:tournaments:{tournamentId}", ...)`, which edit and delete tournament already use.

### Use cases

Each folder under `Neba.Api/Features/Tournaments/` holds Endpoint, Summary, Handler and Command or Query, plus Request validator where the request has rules. All endpoints use `Group<TournamentsEndpointGroup>()`, version 1.0 of `Tournaments`, `NoStorePreProcessor`, and `WithName` equal to the folder name. Tag `Admin` on the four write routes.

| Folder | `Configure` | Auth | Produces |
| --- | --- | --- | --- |
| `UploadTournamentArtifactFile` | `Post("artifacts/files")`, `AllowFileUploads()` | `UploadTournamentArtifacts` | 200, 400, 401, 403 |
| `AddTournamentArtifact` | `Post("{tournamentId}/artifacts")` | `UploadTournamentArtifacts` | 201, 400, 401, 403, 404, 422 |
| `ListTournamentArtifacts` | `Get("{tournamentId}/artifacts")` | `AllowAnonymous()` | 200, 400, 404 |
| `DownloadTournamentArtifact` | `Get("{tournamentId}/artifacts/{artifactId}/file")` | `AllowAnonymous()` | 200, 400, 404 |
| `EditTournamentArtifact` | `Put("{tournamentId}/artifacts/{artifactId}")` | `EditTournamentArtifacts` | 204, 400, 401, 403, 404, 422 |
| `DeleteTournamentArtifact` | `Delete("{tournamentId}/artifacts/{artifactId}")` | `DeleteTournamentArtifacts` | 204, 400, 401, 403 |

The List and Download endpoints are anonymous and called from the tournament page, so both add `.RequireOwnRateLimiting(RateLimitingConfiguration.TournamentPagePolicy)` to `Options` and `429` to `Produces`, as `GetTournamentEndpoint` does. Both use the `Public` tag.

**Upload** has no handler: the endpoint stages the file, as `UploadArticleAttachmentEndpoint` does. In `Neba.Api.Contracts/Uploads/UploadedFileResponse.cs`, change the `Url` comment: a file in a private container cannot be opened at that address.

```csharp
var file = await stagingService.StageUploadAsync(
    req.File, TournamentArtifactFiles.Container, TournamentArtifactFiles.Folder, null, ct);

// The shared upload response, so the website's FileUpload control works unchanged.
await Send.OkAsync(new UploadedFileResponse
{
    Container = file.Container,
    Path = file.Path,
    FileName = req.File.FileName,
    ContentType = file.ContentType,
    SizeInBytes = file.SizeInBytes,
    Url = fileStorageService.GetBlobUri(file.Container, file.Path)
}, ct);
```

Its validator copies `UploadArticleAttachmentRequestValidator`, with `TournamentArtifactFiles.AllowedContentTypes`, `TournamentArtifactLimits.MaxFileBytes` and codes starting `UploadTournamentArtifactFile.`.

**Request types** for List, Download and Delete live in their use-case folders, as `ListTournamentFinesRequest` does. Each has a validator that calls `IsUlid` on every ID, so a malformed ID answers 400.

```csharp
internal sealed class ListTournamentArtifactsRequest
{
    [BindFrom("tournamentId")]
    public string TournamentId { get; set; } = string.Empty;
}

internal sealed class DownloadTournamentArtifactRequest
{
    [BindFrom("tournamentId")]
    public string TournamentId { get; set; } = string.Empty;

    [BindFrom("artifactId")]
    public string ArtifactId { get; set; } = string.Empty;
}

// DeleteTournamentArtifactRequest has the same two properties as Download.
```

**Mapping** (`TournamentArtifactMapping`, in `Features/Tournaments/`): `ToDto()` copies the entity into `TournamentArtifactDto`, with `Id` and `SquadId` as strings, `Category.Name`, `Audience.Name`, and the file's content type and size. `ToResponse(bool includeAddedBy)` copies the DTO into `TournamentArtifactResponse`, with `AddedBy` null when the flag is false.

**Add.** Validator: `TournamentId` `IsUlid`; `Artifact` not null with `TournamentArtifactInputValidator`; `File` not null. The endpoint passes `User.CallerDisplayName` as `AddedBy` and answers 201 with the ID and no `Location`, as `GiveFineEndpoint` does.

```csharp
internal sealed record AddTournamentArtifactCommand : ICommand<TournamentArtifactId>
{
    public required TournamentId TournamentId { get; init; }
    public required TournamentArtifactDetails Details { get; init; }
    public required StoredFile File { get; init; }
    public required string AddedBy { get; init; }
}

internal sealed class AddTournamentArtifactCommandHandler(AppDbContext appDbContext, IFusionCache cache, TimeProvider timeProvider)
    : ICommandHandler<AddTournamentArtifactCommand, TournamentArtifactId>
{
    public async Task<ErrorOr<TournamentArtifactId>> HandleAsync(AddTournamentArtifactCommand command, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(t => t.Id == command.TournamentId)
            .Select(t => new { SquadIds = t.Squads.Select(squad => squad.Id).ToList() })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentArtifactErrors.TournamentNotFound(command.TournamentId);
        }

        if (!TournamentArtifactFiles.IsArtifactUpload(command.File))
        {
            return TournamentArtifactErrors.FileNotUploaded;
        }

        var claim = await StoredFileClaim.EnsureClaimableAsync(
            appDbContext, command.File, current: null, TournamentArtifactErrors.FileNotUploaded, cancellationToken);

        if (claim.IsError)
        {
            return claim.Errors;
        }

        var artifact = TournamentArtifact.Create(
            command.TournamentId, command.Details, command.File, tournament.SquadIds, command.AddedBy, timeProvider.GetUtcNow());

        if (artifact.IsError)
        {
            return artifact.Errors;
        }

        appDbContext.TournamentArtifacts.Add(artifact.Value);
        await PendingUploadCleaner.RemoveClaimedAsync(appDbContext, command.File, cancellationToken);
        await appDbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync($"neba:tournaments:{command.TournamentId}", token: cancellationToken);

        return artifact.Value.Id;
    }
}
```

**List.** The query is cached and holds every artifact; the endpoint filters.

```csharp
internal sealed record ListTournamentArtifactsQuery : ICachedQuery<ErrorOr<IReadOnlyCollection<TournamentArtifactDto>>>
{
    public required TournamentId TournamentId { get; init; }
    public CacheDescriptor Cache => CacheDescriptors.Tournaments.Artifacts(TournamentId);
    public TimeSpan Expiry => TimeSpan.FromHours(12);
}

// Primitives only: cached DTOs never hold SmartEnum instances.
internal sealed record TournamentArtifactDto
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required string Audience { get; init; }
    public required string ContentType { get; init; }
    public required long SizeInBytes { get; init; }
    public string? SquadId { get; init; }
    public required DateTimeOffset AddedAtUtc { get; init; }
    public required string AddedBy { get; init; }
}

// Handler
if (!await appDbContext.Tournaments.AnyAsync(t => t.Id == query.TournamentId, cancellationToken))
{
    return TournamentArtifactErrors.TournamentNotFound(query.TournamentId);
}

var artifacts = await appDbContext.TournamentArtifacts
    .AsNoTracking()
    .Where(a => a.TournamentId == query.TournamentId)
    .OrderByDescending(a => a.AddedAtUtc)
    .ToListAsync(cancellationToken);

IReadOnlyCollection<TournamentArtifactDto> result = [.. artifacts.Select(a => a.ToDto())];
return result.ToErrorOr();

// Endpoint
var canView = User.HasAnyPermission([PermissionCatalog.ViewTournamentArtifacts]);

var items = result.Value
    .Where(a => canView || a.Audience == ArtifactAudience.Public.Name)
    .Select(a => a.ToResponse(includeAddedBy: canView));
```

**Download.** Not cached.

```csharp
internal sealed record DownloadTournamentArtifactQuery : IQuery<ErrorOr<TournamentArtifactFileDto>>
{
    public required TournamentId TournamentId { get; init; }
    public required TournamentArtifactId ArtifactId { get; init; }
    public required bool IncludeStaffOnly { get; init; }
}

internal sealed record TournamentArtifactFileDto(byte[] Content, string ContentType, string FileName);

// Handler (AppDbContext, IFileStorageService)
var artifact = await appDbContext.TournamentArtifacts
    .AsNoTracking()
    .SingleOrDefaultAsync(a => a.Id == query.ArtifactId && a.TournamentId == query.TournamentId, cancellationToken);

// A staff-only file answers as a missing one does.
if (artifact is null || (!query.IncludeStaffOnly && artifact.Audience != ArtifactAudience.Public))
{
    return TournamentArtifactErrors.NotFound(query.ArtifactId);
}

var content = await fileStorageService.GetBytesAsync(artifact.File.Container, artifact.File.Path, cancellationToken);

return content is null
    ? TournamentArtifactErrors.NotFound(query.ArtifactId)
    : new TournamentArtifactFileDto(content, artifact.File.ContentType, artifact.Name + TournamentArtifactFiles.ExtensionFor(artifact.File.ContentType));

// Endpoint, on success. Send.BytesAsync with a file name marks it as an attachment; the website decides what opens inline.
HttpContext.Response.Headers.XContentTypeOptions = "nosniff";
await Send.BytesAsync(result.Value.Content, fileName: result.Value.FileName, contentType: result.Value.ContentType, cancellation: ct);
```

A storage failure (not a missing blob) throws and answers 500; the list is not affected.

**Edit.** Validator: both IDs `IsUlid`, `Artifact` with `TournamentArtifactInputValidator`. Command: `TournamentId`, `ArtifactId`, `Details`. Handler: load the artifact by both IDs (tracked), 404 if missing; load the tournament's squad IDs; `artifact.Update(...)`; save; clear the cache; 204.

**Delete.**

```csharp
var artifact = await appDbContext.TournamentArtifacts
    .SingleOrDefaultAsync(a => a.Id == command.ArtifactId && a.TournamentId == command.TournamentId, cancellationToken);

if (artifact is null)
{
    return Result.Deleted;
}

appDbContext.TournamentArtifacts.Remove(artifact);
await appDbContext.SaveChangesAsync(cancellationToken);
await cache.RemoveByTagAsync($"neba:tournaments:{command.TournamentId}", token: cancellationToken);

backgroundJobScheduler.Enqueue(new DeleteStoredFilesJob
{
    Files = [new BlobReference { Container = artifact.File.Container, Path = artifact.File.Path }]
});

return Result.Deleted;
```

Summaries, one line each, plus the response list:

| Use case | Summary text |
| --- | --- |
| Upload | Uploads a file ahead of adding it as a tournament artifact. An unused upload is removed later. |
| Add | Adds an uploaded file to a tournament. |
| List | Lists a tournament's artifacts, newest first. Staff-only files need Tournaments.ViewArtifacts. |
| Download | Downloads one artifact's file. A staff-only file needs Tournaments.ViewArtifacts and otherwise answers 404. |
| Edit | Changes an artifact's name, category, audience or squad. |
| Delete | Deletes an artifact and its file. Answers 204 when it is already gone. |

### Delete tournament

`DeleteTournament/DeleteTournamentCommandHandler.cs`: after the guard checks and before `Remove(tournament)`:

```csharp
var artifacts = await appDbContext.TournamentArtifacts
    .Where(a => a.TournamentId == command.TournamentId)
    .ToListAsync(cancellationToken);

appDbContext.TournamentArtifacts.RemoveRange(artifacts);
```

After the save, queue their files:

```csharp
if (artifacts.Count > 0)
{
    backgroundJobScheduler.Enqueue(new DeleteStoredFilesJob
    {
        Files = [.. artifacts.Select(a => new BlobReference { Container = a.File.Container, Path = a.File.Path })]
    });
}
```

### Tests

`Neba.TestFactory/Tournaments/TournamentArtifactFactory.cs`: `Create(...)` with every argument nullable and these defaults (name "Cut sheet", Results, Public, no squad, a PDF in `bowlneba-private` under `uploads/tournaments/artifacts/`, "staff@bowlneba.com", a fixed time), and `Bogus(int count, int? seed)`. `Create()` builds through `TournamentArtifact.Create`.

| Tests | Cases |
| --- | --- |
| Domain unit | name required, too long, trimmed; squad of another tournament; update changes all four fields |
| `IsArtifactUpload` unit | wrong container, wrong folder, wrong content type, good file |
| Validator unit | each rule; upload type and size |
| Endpoint unit (Verify, fixed seed) | list hides staff files and `AddedBy` without View; errors map to 404 and 422; download sets `nosniff` |
| Handler integration | add claims the upload and refuses one staged elsewhere; list newest first; download hides staff-only, and another tournament's artifact; download name's extension follows the content type, not the uploaded name; edit; delete twice; tournament delete removes rows and queues files; removing a squad clears `SquadId` |
| Authorization integration | all six routes: anonymous, signed in without the permission, with it; anonymous download of a public file works |

### Docs

- `docs/ubiquitous-language.md`: **Tournament Artifact**, **Artifact Category**, **Artifact Audience**.
- `docs/policies/README.md`: a row for each of the four permissions.
- `docs/design/tournament-portal/README.md`: a new decision row saying kind and replace-on-remake from D-62 moved to the report tickets, and that there is no feature flag.

## Phase 2: UI

Paths are under `src/Neba.Website.Server/`. Add `using` lines and XML comments as the neighbouring files do. The mockups are the source for layout.

### Sidebar and area

`Tournaments/Portal/TournamentArea.cs`: `Group` is now optional.

```csharp
/// <summary>One of <see cref="TournamentAreaGroups"/>, or null for a link of its own under Overview.</summary>
public string? Group { get; init; }
```

`Tournaments/Portal/TournamentAreas.cs`:

```csharp
/// <summary>The value of <c>Permissions.ViewTournamentArtifacts.PolicyName</c>, which an attribute cannot read.</summary>
public const string ArtifactsPolicy = "Permission:Tournaments.ViewArtifacts";

public static readonly TournamentArea Artifacts = new()
{
    Name = "Artifacts",
    Path = "artifacts",
    Icon = "folder",
    Permission = Permissions.ViewTournamentArtifacts
};
```

`TournamentAreaCatalog.Registered`: add `TournamentAreas.Artifacts` first.

`Layout/TournamentPortalSidebar.razor`: ungrouped areas come first and have no heading.

```razor
@foreach (var group in _groups)
{
    @if (group.Key is not null)
    {
        <h2 class="side-group">@group.Key</h2>
    }
    ...
}
```

```csharp
private IReadOnlyCollection<IGrouping<string?, TournamentArea>> _groups = [];

// OrderBy is stable: groups keep their registration order, and the ungrouped one moves to the front.
_groups = [.. Catalog.VisibleTo(user, IsTeamEvent).GroupBy(area => area.Group).OrderBy(group => group.Key is not null)];
```

### Shared text

`Tournaments/ArtifactText.cs`

```csharp
internal static class ArtifactText
{
    public static IReadOnlyList<string> CategoryOrder { get; } =
        [ArtifactCategoryNames.Results, ArtifactCategoryNames.Financial, ArtifactCategoryNames.Usbc];

    /// <summary>For example "PDF, 312 KB".</summary>
    public static string TypeAndSize(TournamentArtifactResponse artifact)
        => TypeName(artifact.ContentType) + ", " + Size(artifact.SizeInBytes);

    public static string Icon(string contentType)
        => TypeName(contentType) switch
        {
            "Excel" => "table",
            "JPEG" or "PNG" or "GIF" or "WebP" => "image",
            _ => "description"
        };

    private static string TypeName(string contentType)
        => contentType switch
        {
            "application/pdf" => "PDF",
            "application/msword" or "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => "Word",
            "application/vnd.ms-excel" or "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" => "Excel",
            "image/jpeg" => "JPEG",
            "image/png" => "PNG",
            "image/gif" => "GIF",
            "image/webp" => "WebP",
            _ => "File"
        };

    private static string Size(long bytes)
        => bytes >= 1024 * 1024
            ? (bytes / (1024d * 1024d)).ToString("0.#", CultureInfo.InvariantCulture) + " MB"
            : Math.Max(1, bytes / 1024).ToString(CultureInfo.InvariantCulture) + " KB";
}
```

### File route

`Tournaments/ArtifactFileEndpoint.cs`; in `Program.cs`, `app.MapArtifactFile();` beside `app.MapScoreSheet();`.

```csharp
internal static class ArtifactFileEndpoint
{
    private const string Route = "/tournaments/{id}/artifacts/{artifactId}/file";

    public static string Href(string tournamentId, string artifactId)
        => $"/tournaments/{Uri.EscapeDataString(tournamentId)}/artifacts/{Uri.EscapeDataString(artifactId)}/file";

    extension(IEndpointRouteBuilder endpoints)
    {
        // No sign-in requirement: the API gives a public file to anyone and a staff file only to those who may see it.
        public void MapArtifactFile() => endpoints.MapGet(Route, GetAsync);
    }

    internal static async Task<IResult> GetAsync(
        string id,
        string artifactId,
        ITournamentArtifactsApi artifactsApi,
        HttpContext context,
        ILogger<ArtifactFileMarker> logger,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await artifactsApi.DownloadTournamentArtifactAsync(id, artifactId, cancellationToken);

            if (response.IsSuccessStatusCode && response.Content is { } content)
            {
                var bytes = await content.ReadAsByteArrayAsync(cancellationToken);
                var type = content.Headers.ContentType?.MediaType ?? MediaTypeNames.Application.Octet;
                var opens = type == MediaTypeNames.Application.Pdf || type.StartsWith("image/", StringComparison.Ordinal);

                var disposition = new ContentDispositionHeaderValue(opens ? "inline" : "attachment");
                disposition.SetHttpFileName(
                    content.Headers.ContentDisposition?.FileNameStar
                        ?? content.Headers.ContentDisposition?.FileName?.Trim('"')
                        ?? "file");

                context.Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
                context.Response.Headers.CacheControl = "no-store";
                context.Response.Headers.XContentTypeOptions = "nosniff";

                return Results.File(bytes, type);
            }

            logger.LogArtifactFileFailed(id, artifactId, (int?)response.StatusCode, response.Error);

            return response.StatusCode == HttpStatusCode.NotFound
                ? Message("This file is not available.", StatusCodes.Status404NotFound)
                : Failed();
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            logger.LogArtifactFileFailed(id, artifactId, null, ex);
            return Failed();
        }
    }

    private static IResult Failed()
        => Message("The file could not be opened. Close this tab and try again.", StatusCodes.Status502BadGateway);

    private static IResult Message(string text, int status)
        => Results.Text(text, "text/plain; charset=utf-8", statusCode: status);
}

internal sealed class ArtifactFileMarker;
```

`LogArtifactFileFailed` is a `[LoggerMessage]` at Warning with the two IDs, status and exception, as `ScoreSheetLogMessages` is.

### Portal page

`Tournaments/Portal/Artifacts/TournamentArtifacts.razor`

```razor
@page "/tournaments/{Id}/portal/artifacts"
@attribute [Authorize(Policy = TournamentAreas.ArtifactsPolicy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Artifacts - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Artifacts">
    <Actions>
        @if (_mayUpload && _artifacts is not null)
        {
            <button type="button" class="neba-btn neba-btn-primary" @onclick="@(() => Open(DialogKind.Upload))">Upload</button>
        }
    </Actions>
</ManagementPageHeader>

@if (_hasFailed)
{
    <div class="mgmt-sheet mgmt-state" role="alert">
        <p>The artifacts could not be loaded.</p>
        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadAsync">Try again</button>
    </div>
}
else
{
    <DelayedSkeleton IsLoading="@(_artifacts is null)" Label="Loading artifacts">
        <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="6" /></div></Skeleton>
        <ChildContent>
            @if (_artifacts is { Count: 0 })
            {
                <p class="mgmt-sheet artifacts-empty">No artifacts yet.</p>
            }
            else if (_artifacts is not null)
            {
                <ul class="mgmt-sheet artifacts-list">
                    @foreach (var artifact in _artifacts)
                    {
                        <li @key="artifact.Id" class="artifacts-row">
                            <span class="material-symbols-outlined artifacts-type" aria-hidden="true">@ArtifactText.Icon(artifact.ContentType)</span>
                            <div class="artifacts-about">
                                <a class="neba-link" href="@ArtifactFileEndpoint.Href(_tournamentId, artifact.Id)" target="_blank" rel="noopener">@artifact.Name</a>
                                @if (artifact.Audience == ArtifactAudienceNames.StaffOnly)
                                {
                                    <span class="artifacts-badge artifacts-badge--staff">
                                        <span class="material-symbols-outlined" aria-hidden="true">lock</span>Staff only
                                    </span>
                                }
                                @if (SquadOf(artifact) is { } squad)
                                {
                                    <span class="artifacts-badge">
                                        <span class="material-symbols-outlined" aria-hidden="true">schedule</span>
                                        @squad.StartsAt.ToString("ddd h:mm tt", CultureInfo.InvariantCulture)
                                    </span>
                                }
                                <p class="artifacts-detail">@Detail(artifact)</p>
                            </div>
                            <div class="artifacts-actions">
                                @if (_mayEdit)
                                {
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" aria-label="@("Edit " + artifact.Name)"
                                            @onclick="@(() => Open(DialogKind.Edit, artifact))">Edit</button>
                                }
                                @if (_mayDelete)
                                {
                                    <button type="button" class="neba-btn neba-btn-sm neba-btn-danger" aria-label="@("Delete " + artifact.Name)"
                                            @onclick="@(() => Open(DialogKind.Delete, artifact))">Delete</button>
                                }
                            </div>
                        </li>
                    }
                </ul>
            }
        </ChildContent>
    </DelayedSkeleton>
}

@if (_dialog is { Kind: DialogKind.Upload })
{
    <ArtifactFormModal Squads="@_squads" OnSaveAsync="AddAsync" OnClose="CloseDialog" OnReload="ReloadAsync" />
}
else if (_dialog is { Kind: DialogKind.Edit, Artifact: { } editing })
{
    <ArtifactFormModal Artifact="@editing" Squads="@_squads" OnSaveAsync="@(entry => EditAsync(editing, entry))"
                       OnClose="CloseDialog" OnReload="ReloadAsync" />
}
else if (_dialog is { Kind: DialogKind.Delete, Artifact: { } doomed })
{
    <ConfirmFineModal Title="Delete this artifact?"
                      Message="@($"\"{doomed.Name}\" and its file are removed. This cannot be undone.")"
                      ConfirmLabel="Delete artifact"
                      OnConfirmAsync="@(() => DeleteAsync(doomed))" OnClose="CloseDialog" OnReload="ReloadAsync" />
}
```

If Razor rejects the interpolated string in the attribute (see the `@code` rules in `CLAUDE.md`), move it to a method `DeleteMessage(artifact)` in the code-behind.

`TournamentArtifacts.razor.cs` copies the shape of `TournamentFines.razor.cs`: `_work` token restart, `_openId` reload on a new `Id`, `_isDisposed`, permission flags from `AuthenticationState`. The parts that differ:

```csharp
private enum DialogKind { Upload, Edit, Delete }
private sealed record OpenDialog(DialogKind Kind, TournamentArtifactResponse? Artifact);

// In LoadAsync: three calls at once.
var tournamentTask = TournamentLoader.LoadAsync(Id, token);
var squadsTask = Executor.ExecuteAsync("Tournaments", "ListSquads", ct => TournamentsApi.ListSquadsAsync(Id, ct), token);
var artifactsTask = Executor.ExecuteAsync("TournamentArtifacts", "ListTournamentArtifacts", ct => ArtifactsApi.ListTournamentArtifactsAsync(Id, ct), token);
// The page injects ITournamentArtifactsApi ArtifactsApi, plus ITournamentsApi for the squads.
// Any error: _artifacts = null, _hasFailed = true.
// Success: _tournamentId = tournament.Value.Id; _squads = PortalSquad.ListFrom(squads.Value.Items); _artifacts = [.. artifacts.Value.Items];

private PortalSquad? SquadOf(TournamentArtifactResponse artifact)
    => _squads.FirstOrDefault(squad => squad.Id == artifact.SquadId);

private static string Detail(TournamentArtifactResponse artifact)
    => $"{artifact.Category}. {ArtifactText.TypeAndSize(artifact)}. Added {EasternTime.From(artifact.AddedAtUtc):MMM d, yyyy}"
        + (artifact.AddedBy is null ? "." : $" by {artifact.AddedBy}.");

private async Task<ErrorOr<Success>> AddAsync(ArtifactFormEntry entry)
{
    var request = new AddTournamentArtifactRequest { TournamentId = Id, Artifact = entry.Artifact, File = entry.File! };
    var added = await Executor.ExecuteAsync("TournamentArtifacts", "AddTournamentArtifact",
        ct => ArtifactsApi.AddTournamentArtifactAsync(Id, request, ct), CancellationToken.None);

    return added.IsError ? added.Errors : await FinishAsync("File Uploaded", entry.Artifact.Name + " added.");
}

// EditAsync and DeleteAsync have the same shape, with "Changes saved." and "<name> deleted."
// FinishAsync closes the dialog, shows the toast and reloads, as the fines page does.
```

`TournamentArtifacts.razor.css`

```css
.artifacts-list { margin: 0; padding: 0; list-style: none; }
.artifacts-empty { margin: 0; padding: 1.5rem 1.125rem; color: var(--neba-text-muted); }
.artifacts-row { display: flex; flex-wrap: wrap; align-items: center; gap: 0.75rem 1rem; padding: 0.8rem 1rem; border-bottom: 1px solid var(--neba-border); }
.artifacts-row:last-child { border-bottom: 0; }
.artifacts-type { font-size: 1.75rem; color: var(--neba-text-muted); }
.artifacts-about { flex: 1 1 14rem; min-width: 0; }
.artifacts-about a { font-weight: 600; margin-right: 0.35rem; }
.artifacts-detail { margin: 0; font-size: 0.85rem; color: var(--neba-text-muted); overflow-wrap: anywhere; }
.artifacts-actions { display: flex; gap: 0.5rem; }
.artifacts-badge { display: inline-flex; align-items: center; gap: 0.25rem; margin-right: 0.35rem; padding: 0 0.5rem; border: 1px solid var(--neba-border); border-radius: var(--neba-radius); font-size: 0.8rem; font-weight: 600; white-space: nowrap; }
.artifacts-badge .material-symbols-outlined { font-size: 1rem; }
.artifacts-badge--staff { border-color: transparent; background: var(--neba-gold-light); color: var(--neba-on-gold); }
```

Commit 14 adds `HelpDocName="tournament-artifacts"` to the header, together with the help page.

### Form

`Portal/Artifacts/ArtifactFormEntry.cs`

```csharp
/// <summary>What the dialog saves. File is null on an edit.</summary>
public sealed record ArtifactFormEntry(TournamentArtifactInput Artifact, TournamentArtifactFile? File);
```

Public because the dialog's public parameters use it.

`Portal/Artifacts/ArtifactFormModal.razor`

```razor
@inject ApiExecutor Executor
@inject ITournamentArtifactsApi ArtifactsApi

<FineDialog Title="@(Artifact is null ? "Upload a file" : "Edit artifact")" SaveLabel="@(Artifact is null ? "Upload" : "Save changes")"
            IsDirty="@_isDirty" IsReady="@(!_isUploading)" OnSaveAsync="SaveAsync" OnClose="OnClose" OnReload="OnReload">
    @if (Artifact is null)
    {
        <div>
            <FileUpload MaxFiles="1" Accept=".pdf,.doc,.docx,.xls,.xlsx,image/jpeg,image/png,image/gif,image/webp"
                        MaxFileSizeBytes="@TournamentArtifactLimits.MaxFileBytes" Label="Choose a file"
                        OnUploadRequestedAsync="UploadAsync" OnFileUploaded="FileUploaded" OnFileRemoved="FileRemoved"
                        OnBusyChanged="@(busy => _isUploading = busy)" />
            <p class="fine-field-hint">PDF, Word, Excel or image, up to 25 MB.</p>
            @if (_fileProblem is not null)
            {
                <p class="validation-message" role="alert">@_fileProblem</p>
            }
        </div>
    }

    <FineField InputId="artifact-name" Label="Name" Required="true" Hint="@NameHint" Problem="@_nameProblem">
        <input id="artifact-name" class="neba-input" maxlength="@TournamentArtifactLimits.MaxNameLength"
               aria-describedby="@FineField.DescribedBy("artifact-name", NameHint, _nameProblem)"
               @bind="_name" @bind:event="oninput" @bind:after="MarkDirty" />
    </FineField>

    <FineField InputId="artifact-category" Label="Category" Required="true">
        <select id="artifact-category" class="neba-select" @bind="_category" @bind:after="MarkDirty">
            <option value="@ArtifactCategoryValues.Results">Results</option>
            <option value="@ArtifactCategoryValues.Financial">Financial</option>
            <option value="@ArtifactCategoryValues.Usbc">USBC</option>
        </select>
    </FineField>

    <fieldset class="artifact-audience">
        <legend>Who can see it <span class="form-label-required-tag">(required)</span></legend>
        <InputRadioGroup TValue="int" Value="_audience" ValueChanged="ChooseAudience" ValueExpression="() => _audience">
            <label><InputRadio Value="@ArtifactAudienceValues.StaffOnly" /> Staff only</label>
            <label><InputRadio Value="@ArtifactAudienceValues.Public" /> Public, on the tournament page</label>
        </InputRadioGroup>
    </fieldset>

    <FineField InputId="artifact-squad" Label="Squad">
        <select id="artifact-squad" class="neba-select" @bind="_squadId" @bind:after="MarkDirty">
            <option value="">None</option>
            @foreach (var squad in Squads)
            {
                <option @key="squad.Id" value="@squad.Id">@squad.Name, @squad.When</option>
            }
        </select>
    </FineField>
</FineDialog>

@code {
    private const string NameHint = "Bowlers see this as the link text.";

    private string _name = string.Empty;
    private int _category = ArtifactCategoryValues.Results;
    private int _audience = ArtifactAudienceValues.StaffOnly;
    private string _squadId = string.Empty;
    private TournamentArtifactFile? _file;
    private bool _isUploading;
    private bool _isDirty;
    private string? _nameProblem;
    private string? _fileProblem;

    [Parameter] public TournamentArtifactResponse? Artifact { get; set; }
    [Parameter, EditorRequired] public IReadOnlyList<PortalSquad> Squads { get; set; } = [];
    [Parameter, EditorRequired] public Func<ArtifactFormEntry, Task<ErrorOr<Success>>> OnSaveAsync { get; set; } = default!;
    [Parameter, EditorRequired] public EventCallback OnClose { get; set; }
    [Parameter, EditorRequired] public EventCallback OnReload { get; set; }

    protected override void OnInitialized()
    {
        if (Artifact is null)
        {
            return;
        }

        _name = Artifact.Name;
        _category = Artifact.Category switch
        {
            ArtifactCategoryNames.Financial => ArtifactCategoryValues.Financial,
            ArtifactCategoryNames.Usbc => ArtifactCategoryValues.Usbc,
            _ => ArtifactCategoryValues.Results
        };
        _audience = Artifact.Audience == ArtifactAudienceNames.Public
            ? ArtifactAudienceValues.Public
            : ArtifactAudienceValues.StaffOnly;
        _squadId = Artifact.SquadId ?? string.Empty;
    }

    private Task<ErrorOr<UploadedFileResponse>> UploadAsync(
        Stream stream, string fileName, string contentType, IProgress<int> progress, CancellationToken ct)
        => Executor.ExecuteAsync("TournamentArtifacts", "UploadTournamentArtifactFile",
            c => ArtifactsApi.UploadTournamentArtifactFileAsync(new StreamPart(stream, fileName, contentType), c), ct);

    private void FileUploaded(UploadedFileResponse uploaded)
    {
        _file = new TournamentArtifactFile
        {
            Container = uploaded.Container, Path = uploaded.Path,
            ContentType = uploaded.ContentType, SizeInBytes = uploaded.SizeInBytes
        };
        _fileProblem = null;
        MarkDirty();
    }

    private void FileRemoved(UploadedFileResponse _) => _file = null;

    private void ChooseAudience(int audience)
    {
        _audience = audience;
        MarkDirty();
    }

    private void MarkDirty() => _isDirty = true;

    private async Task<ErrorOr<Success>?> SaveAsync()
    {
        _nameProblem = string.IsNullOrWhiteSpace(_name) ? "Enter a name." : null;
        _fileProblem = Artifact is null && _file is null ? "Choose a file." : null;
        StateHasChanged();

        if (_nameProblem is not null || _fileProblem is not null)
        {
            return null;
        }

        return await OnSaveAsync(new(new TournamentArtifactInput
        {
            Name = _name.Trim(),
            Category = _category,
            Audience = _audience,
            SquadId = _squadId.Length == 0 ? null : _squadId
        }, _file));
    }
}
```

`Portal/Artifacts/ArtifactFormModal.razor.css`: the radio choices stack, and the legend matches the other labels. `.fine-field-hint` is scoped to `FineField`, so the file hint needs its own rule here.

```css
.artifact-audience { margin: 0; padding: 0; border: 0; }
.artifact-audience legend { margin-bottom: 0.25rem; padding: 0; font-size: 0.875rem; font-weight: 500; color: var(--neba-gray-700); }
.artifact-audience label { display: flex; align-items: center; gap: 0.5rem; }
.fine-field-hint { margin: 0.25rem 0 0; font-size: 0.85rem; color: var(--neba-text-muted); }
```

The squad list shows "Squad 1, Saturday, 10:00 AM", as the Fines dialog does, not the mockup's "Sat 6:00 PM". The row badge uses the short form.

The mockup keeps **Upload** off until there is a file and a name. Here it is off only while a file uploads, and a missing file or name shows a message on save, as the site's other forms do.

### Public tournament page

`Tournaments/Detail/TournamentFiles.razor`

```razor
@if (HasFailed)
{
    <p class="td-files__failed" role="alert">Files could not be loaded.</p>
}
else if (PublicFiles.Count > 0)
{
    <details class="td-files" open>
        <summary><h2 class="td-section-title td-files__title">Files</h2></summary>
        @foreach (var category in ArtifactText.CategoryOrder)
        {
            var files = PublicFiles.Where(file => file.Category == category).ToList();

            @if (files.Count > 0)
            {
                <h3 class="td-files__category">@category</h3>
                <ul class="td-files__list">
                    @foreach (var file in files)
                    {
                        <li @key="file.Id">
                            <a class="neba-card td-files__tile" href="@ArtifactFileEndpoint.Href(TournamentId, file.Id)" target="_blank" rel="noopener">
                                <span class="material-symbols-outlined" aria-hidden="true">@ArtifactText.Icon(file.ContentType)</span>
                                <span>
                                    <span class="td-files__name">@file.Name</span>
                                    <span class="td-files__meta">@ArtifactText.TypeAndSize(file)</span>
                                </span>
                            </a>
                        </li>
                    }
                </ul>
            }
        }
    </details>
}

@code {
    [Parameter, EditorRequired] public string TournamentId { get; set; } = string.Empty;
    [Parameter, EditorRequired] public IReadOnlyCollection<TournamentArtifactResponse> PublicFiles { get; set; } = [];
    [Parameter] public bool HasFailed { get; set; }
}
```

`TournamentFiles.razor.css`: `.td-section-title` is scoped to `TournamentDetail.razor.css`, so copy its rules here.

```css
.td-section-title { font-family: var(--neba-font-display); font-size: 1.125rem; font-weight: 600; color: var(--neba-text); margin: 0; padding-top: 0.75rem; border-top: 2px solid var(--neba-gray-200); }
.td-files summary { list-style: none; cursor: pointer; }
.td-files summary::-webkit-details-marker { display: none; }
.td-files__title { display: flex; justify-content: space-between; align-items: center; }
.td-files__title::after { content: "expand_more"; font-family: "Material Symbols Outlined"; font-size: 1.5rem; font-weight: 400; }
.td-files[open] .td-files__title::after { content: "expand_less"; }
.td-files__category { margin: 0.75rem 0 0.4rem; font-size: 0.85rem; color: var(--neba-text-muted); }
.td-files__list { display: flex; flex-direction: column; gap: 0.5rem; margin: 0; padding: 0; list-style: none; }
.td-files__tile { display: flex; align-items: center; gap: 0.7rem; padding: 0.65rem 0.8rem; text-decoration: none; }
.td-files__name { display: block; font-weight: 600; line-height: 1.3; overflow-wrap: anywhere; }
.td-files__meta { display: block; font-size: 0.85rem; color: var(--neba-text-muted); }
.td-files__failed { color: var(--neba-text-muted); }
```

`Tournaments/Detail/TournamentDetail.razor`:

- Put `<TournamentFiles>` last inside `<aside class="td-body__rail">`.
- Add `@inject ITournamentArtifactsApi ArtifactsApi`. Every existing bUnit test of this page must register it.
- The page loads the list, not the component, because the right column draws only when `HasRailContent` is true.

```csharp
private IReadOnlyCollection<TournamentArtifactResponse> _publicFiles = [];
private bool _filesFailed;

private async Task LoadFilesAsync()
{
    var result = await ApiExecutor.ExecuteAsync(
        "TournamentArtifactsApi", "ListTournamentArtifacts",
        ct => ArtifactsApi.ListTournamentArtifactsAsync(Id, ct), _disposed.Token);

    if (_disposed.IsCancellationRequested)
    {
        return;
    }

    _filesFailed = result.IsError;

    // The API also returns staff files to signed-in staff. This page shows public ones to everyone.
    _publicFiles = result.IsError
        ? []
        : [.. result.Value.Items.Where(file => file.Audience == ArtifactAudienceNames.Public)];
}
```

In `OnInitializedAsync`, start it beside the eligible bowlers load: after `_isLoading = false`, start both, call `StateHasChanged()`, then await both. Check `_disposed` before starting, as `LoadEligibleBowlersAsync` does. Add `|| _publicFiles.Count > 0 || _filesFailed` to `HasRailContent`.

**Check in the browser:** the right column is sticky above 1100px. If **Files** cannot be reached on a short laptop screen until the end of the page, drop `position: sticky` for a column taller than the window.

Done: CSS cannot test for that height, so the column is not sticky whenever it holds **Files**.

### Tests

| Tests | Cases |
| --- | --- |
| bUnit, portal page | rows, Staff only and squad badges, empty state, failed load, each button follows its permission |
| bUnit, form | Staff only by default, save off during upload, missing file and name messages, edit has no file and starts with the saved values, discard warning |
| bUnit, `TournamentFiles` | category order, hidden when empty, failed load |
| bUnit, tournament page | staff-only files never shown; the right column appears for a tournament whose only rail content is files |
| Website unit, `ArtifactText` and file route | type and size text; inline or download by type, headers, 404 and error messages |
| Sidebar and catalog | ungrouped area first with no heading, hidden without View |
| E2E | `tests/e2e/mock-api/mock-api-server.ts`: list, upload, add, edit, delete and file routes with their own data. One spec: staff upload a public file and it shows on the tournament page |

Build Blazor test responses with `StubApiResponse<T>`.

### Docs and release

- `docs/help/tournament-artifacts.md` (skill `help-documentation`).
- `docs/go-live/v1.6.0.md`: after the deploy, upload the printouts for tournaments before 2027.

### Mockups

In `docs/plans/mockups/tournament-artifacts/`. Each has a light and dark button. **Chosen and locked:** portal option 2, with the squad day and time as a badge; `form.html`. Public: tiles in the right column (`public-option-2-rail.html`), **Files** last there, so last on the page below 1100px. The section collapses from its heading and starts open.

- `portal-option-1.html`: portal list as a table. On a phone, tap a row for squad, date and buttons.
- `portal-option-2.html`: portal list as rows, with Staff only beside the name and no mark on public files.
- `form.html`: the upload and edit dialog.
- `public-option-1.html`: public **Files** as a grouped list of links.
- `public-option-2.html`: public **Files** as grouped tiles.
- `public-option-2-rail.html`: the same tiles stacked in the page's right column.

## Commit plan

Each commit builds and passes its own tests, and holds the tests for its code. Tick progress under **Implementing this plan**.

- **1. Add the tournament artifacts plan**
  `docs/plans/tournament-artifacts.md`, `docs/plans/mockups/tournament-artifacts/`.
  So the session that builds it has the plan in the branch.
- **2. Add the tournament artifact permissions**
  `Permission.cs`, `SecurityRoleSeeder.cs`, `docs/policies/README.md`, the tests that list permissions or role grants.
  Endpoints and pages need them to exist first.
- **3. Add the tournament artifact type and table**
  `TournamentArtifactValues.cs`, the `Tournaments/Domain/` types, the configuration, `AppDbContext`, the migration, `TournamentArtifactFactory`, domain tests, `AuditingConfiguration.cs` and the audit inventory `.verified.txt`, `docs/ubiquitous-language.md`.
  The base every route builds on.
- **4. Delete a tournament's artifacts with it**
  `DeleteTournamentCommandHandler.cs` and its tests.
  Before anything can add a row, so a tournament delete never fails on the foreign key or leaves files behind.
- **5. List and download tournament artifacts**
  Contracts and Refit methods for the two GETs, `ListTournamentArtifacts`, `DownloadTournamentArtifact`, the cache descriptor, result sender, `TournamentArtifactRequestRules`, the request types and validators, `TournamentArtifactMapping`, `TournamentArtifactFiles.ExtensionFor`, the client registration, tests.
  The reads come before the writes, and they hold the rule for who sees what.
- **6. Upload and add tournament artifacts**
  Contracts and Refit methods, `TournamentArtifactFiles`, the input validator and mapper, `UploadTournamentArtifactFile`, `AddTournamentArtifact`, the `UploadedFileResponse` comment, tests.
  The claim check ships with the only route that needs it.
- **7. Edit and delete tournament artifacts**
  Contracts and Refit methods, `EditTournamentArtifact`, `DeleteTournamentArtifact`, tests.
  Completes the API.
- **8. Serve artifact files from the website**
  `ArtifactFileEndpoint.cs`, `ArtifactText.cs`, `Program.cs`, tests.
  Both pages link to it.
- **9. Let a portal area sit outside the groups**
  `TournamentArea.cs`, `TournamentPortalSidebar.razor`, sidebar tests.
  A change to the portal frame, reviewed on its own. No area uses it yet.
- **10. Add the Artifacts page to the Tournament Portal**
  The page (`.razor`, `.razor.cs`, `.razor.css`), `ArtifactFormModal` (with its `.razor.css`), `ArtifactFormEntry`, the area in `TournamentAreas` and `TournamentAreaCatalog`, bUnit tests for the list and the dialog.
  The page and its sidebar link arrive together, so no link leads nowhere. Holds the list, upload, edit and delete.
  Also `.gitignore`: its `artifacts/` rule hides `Portal/Artifacts/` on macOS, so it has an exception.
- **11. Add artifact routes to the e2e mock API**
  `tests/e2e/mock-api/mock-api-server.ts`.
  Before the tournament page calls the list, or every existing tournament page spec shows "Files could not be loaded".
- **12. Show public files on the tournament page**
  `TournamentFiles.razor` and its styles, `TournamentDetail.razor`, bUnit tests, and an `ITournamentArtifactsApi` registration with a list setup in every existing tournament page test.
  What bowlers see.
- **13. Add the tournament artifacts e2e spec**
  One spec under `tests/e2e/`.
  Proves upload to public page in a real browser.
- **14. Document tournament artifacts**
  `docs/help/tournament-artifacts.md`, `HelpDocName` on `TournamentArtifacts.razor`, `docs/go-live/v1.6.0.md`, `docs/design/tournament-portal/README.md`.
  Help for staff, the upload step for past printouts, and the design decisions that changed.
- **15. Run dotnet format**
  Run `dotnet format` at the repository root and commit the files it changed, by name. If nothing changed, tick the box without committing.

Commit 10 is large. If the dialog makes it hard to review, split it: the page with its list first, then upload and edit, then delete.
