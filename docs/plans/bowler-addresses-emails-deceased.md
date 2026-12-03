# Bowler addresses, emails and deceased mark

Bring each bowler's mailing address, email and deceased mark from the management software (the Software) to the website, once by a LINQPad import and from then on through the existing `/legacy` bowler sync. Deceased bowlers drop out of the bowler searches and pickers where they cannot be chosen, and stay everywhere history is shown. GitHub issue #294 (parent #291, milestone v1.5.0).

## Implementing this plan

This file is about 2,000 lines, mostly code. **Do not read it all.** Read, in order:

1. This section.
2. "Decisions locked in during scoping" (the rules every commit follows).
3. Phase 1's "Notes: plan versus code, and not checked" (at the end of Phase 1).
4. "Commit plan".
5. Then only the sections the current commit needs (map below).

Phase 2 has no UI work; read it only for commit 9's help lines.

### Precedence

When two parts disagree: the decisions win, then the Phase 1 notes, then the code drafts, then #294 and older docs (`docs/plans/software-backdoor-weekly-sync.md`, the ubiquitous language). The repository wins over the plan on any name that does not match (a type, method, file or namespace); fix the plan when you find one.

### State of the drafts

- Nothing in the drafts has been compiled or run. Names were checked against the repository by grep on 2026-12-01: `DiscordAlert(Severity, Title, Body, Metadata)`, `DiscordFieldFormatter.JoinLines`, `AppDbContext.HistoricalTournamentResults`, `EmailAddressFactory`, `AddressFactory`, `DiscordAlertFactory`, `KeyedLockDoubles`, `FactsReaderDoubles`, `AdvancementWriteContext`, `LegacySqlServerFixture`, `LegacyDatabasesTestScope`, and every test file the plan says to extend.
- Diff blocks show only the changed lines; `...` stands for unchanged code. Read the real file before editing.
- Assumed, to confirm in the named commit:
  - EF reads an optional complex address with nullable columns and round-trips a region-only address (commit 3, `BowlerContactPersistenceTests`).
  - The migration generates as predicted with `dotnet ef` 11 against EF 10.0.15 (commit 3; run the checks under "Migration `AddBowlerContactAndDeceased`").
  - Dapper matches `LegacyBowlerRow`'s constructor with the aliased columns in constructor order, and no analyzer rejects the interpolated SQL (commit 4).
  - `FeatureBoundaryTests` accepts `Legacy` using `Contacts.Domain` (commit 5).
- Dependencies: commit 3 needs commit 2 (`ToRegionOnly`). Commit 5 needs commit 4 (the row's new fields). Commit 6 needs commits 3 to 5. Commit 7 needs commit 6 (`ApplyContact`, `LegacyContactAlerts`).

### Per-commit procedure

1. Read the commit's entry in "Commit plan" and the sections the map names.
2. Make the changes yourself, in this session.
3. Build: `dotnet build`.
4. Run that commit's tests only, for example `dotnet test --project tests/Neba.Api.Tests --filter-class "*LegacyContactMappingTests"`; then `dotnet test --filter-trait "Category=Unit"`. Integration tests need Docker running. Read each project's summary line: a project with no matching tests exits 8, which is not a failure. Show failing tests and their messages, not whole logs.
5. Fix failures. If the code had to differ from the plan, update the plan's code block or notes in the same commit.
6. Stage the commit's files by name (never `git add -A`), commit with the subject from the commit plan and the session's attribution trailer.
7. Tick the commit's box under "Progress" (include the plan file in that commit).

### Do not

- Do not spawn subagents. Agents drafted this plan; the implementation is done in this session.
- Do not add an `includeDeceased` option to `GET /bowlers` or a global EF query filter for deceased bowlers.
- Do not clear `IsDeceased` anywhere, or take an address or email from the Software for a deceased bowler.
- Do not clear a deceased bowler's date of birth.
- Do not take coordinates from the Software in the sync (only the LINQPad import does, once).
- Do not return `Address`, `EmailAddress`, `IsDeceased` or `LegacyAddressText` from any endpoint, or display them.
- Do not put an address or email in a log message or Discord alert; IDs and reasons only.
- Do not change any page or component in `src/Neba.Website.Server`.
- Do not write the LINQPad script or the Software change on this branch; those are hand-over prompts for after the deploy.
- Do not bump `<Version>`; it is already 1.5.0 for `release/v1.5.0`.

### Before specific commits

- **Commit 3:** Docker running (integration tests). The audit inventory snapshot gains 11 rows; review the received file, then accept it (rename `.received.txt` to `.verified.txt`). Check the generated migration against the list under "Migration `AddBowlerContactAndDeceased`" and stop if any check fails.
- **Commits 4, 6, 7:** Docker running; the legacy tests start a SQL Server container.
- **After commit 10:** run the whole suite. The replace-a-finalist follow-up is done; see Phase 2.

### Commit to section map

| Commit | Sections to read |
| --- | --- |
| 1 | None (stage this file) |
| 2 | Phase 1 › Domain layer › `Address.cs`; Tests › Test list › `AddressTests.cs` |
| 3 | Phase 1 › Domain layer › `Bowler.cs`; Database layer (both parts); Tests › Factories (`BowlerFactory`); Tests › Test list › `BowlerDeceasedTests.cs`, Database, `BowlerContactExposureTests.cs`, `BowlerColumnClassificationTests.cs`; Decisions › Classification |
| 4 | Legacy sync layer › `LegacyBowlerRow.cs`; Tests › The Software's table in tests; Tests › Factories (`LegacyBowlerRowFactory`) |
| 5 | Legacy sync layer › `LegacyContactMapping.cs`; Tests › Test list › `LegacyContactMappingTests.cs`; Decisions › Address, Sync rules |
| 6 | Legacy sync layer › `LegacyBowlerMapping.cs`, `LegacyContactAlerts.cs`, `NewBowler.cs`, `UpdateBowler.cs` (create fallback only), `BowlerWeeklySyncJob.cs` (create path only), Both membership jobs; Tests › Test list › `LegacyBowlerMappingTests.cs`, `NewBowlerTests.cs`, membership tests, `UpdateBowlerTests.cs` (create fallback); Decisions › Deceased mark |
| 7 | Legacy sync layer › `UpdateBowler.cs` (`ApplyLegacyUpdate`), `BowlerWeeklySyncJob.cs`; Tests › Test list › `UpdateBowlerTests.cs`, `WeeklyLegacySyncTests.cs`; Decisions › Sync rules, Deceased mark |
| 8 | Queries and handlers › `SearchBowlersQueryHandler.cs`, `ListEligibleBowlersQueryHandler.cs`, `StageResultRowsReader.cs`; Tests › Test list › Query tests; Decisions › Where deceased bowlers come back |
| 9 | Domain layer › `SeriesAdvancementErrors.cs`; Queries and handlers › `CreateStageOverrideCommandHandler.cs`, `ReplaceFinalistCommandHandler.cs`; Tests › Test list › Handler tests, `SeriesAdvancementErrorsTests.cs`; Phase 2 › Help docs |
| 10 | Phase 1 › Docs; Decisions › Where deceased bowlers come back |

### Mockups

None. There is no UI work.

### Progress

- [x] 1. Add the bowler contact and deceased plan
- [x] 2. Add region-only addresses
- [x] 3. Store bowler address, email and deceased mark
- [x] 4. Read the Software's address, email and deceased columns
- [x] 5. Read and normalize Software addresses and emails
- [x] 6. Create bowlers with Software contact details
- [x] 7. Apply Software updates to address, email and deceased mark
- [x] 8. Leave deceased bowlers out of searches and pickers
- [x] 9. Refuse deceased bowlers as stage or finalist picks
- [x] 10. Document the deceased bowler rules

## Decisions locked in during scoping

All decided on 2026-12-01 with the product owner. Where a decision departs from #294's text or its tech lead notes, it says *supersedes*.

### Scope

- **Backend only.** Phase 2 has no UI work. Deceased bowlers disappear from three lists without any page change.
- **Email is in scope**, as #294 says.
- **No new permission, policy or role.** Every write comes through the `/legacy` endpoints (guarded by `LegacyApiKeyFilter`) or the LINQPad import. No endpoint returns an address, email or the deceased mark. The three list filters and two refusals keep each endpoint's current authorization.
- **Not critical.** The NFR checkpoint was skipped: the existing `[PersonalData]`/`[PrivateData]` classification and audit scrubbing (#292, closed) cover the new fields, and the import has a dry run and a report.
- Out of scope, as #294 says: phone numbers, address verification (#295), editing addresses on the website. Also out: marking a bowler deceased on the website (a later release, which reuses `Bowler.MarkDeceased()`).

### Address

- `Bowler.Address` is the shared `Neba.Api.Contacts.Domain.Address` value object. The bowler columns keep the names `region` and `postal_code`. Bowling centers rename them to `state`; bowlers do not, because a bowler's address can be Canadian.
- An address counts as **verified** when it has coordinates. A bowler's coordinates are optional.
- `HasAddress` already leaves coordinates optional (`Sponsor.BusinessAddress` relies on that) and `BowlingCenterConfiguration` marks them required itself. So `AddressConfiguration` does not change. *Supersedes* the tech lead note "AddressConfiguration makes coordinates required today; make that the owner's choice": the snapshot shows the owner already chooses.
- The Software has no country or unit. Country comes from its two-letter state: a US state gives United States, a Canadian province code gives Canada, anything else cannot be read. The Software's `MailingAddress_Street` (50 characters) holds street and unit together and goes into `Street`, with `Unit` null.
- The Software's address and email columns are all `NOT NULL`: a blank there is `''`, not null. Its columns are `MailingAddress_Street`, `MailingAddress_City`, `MailingAddress_State` (2), `MailingAddress_Zip` (9, digits with no dash), `MailingAddress_Latitude` (decimal 7,5), `MailingAddress_Longitude` (decimal 8,5), `MailingAddress_Verified`, `Email` (50) and `Deceased` (bit), from `nebamgmt-v3/Data/NEBA.Data/NEBADataModel.edmx.sql`.

### Sync rules (restated from #294)

- The Software stays the source for addresses until it retires.
- When the Software's address differs from the website's, the Software's replaces it and the coordinates are cleared.
- Compare a normalized one-line form (case, spacing and postal punctuation ignored; the website's `Street` and `Unit` joined), so an address the website split into street and unit does not read as changed.
- A blank address or email in the Software never removes the website's.
- The first import brings the Software's coordinates when latitude and longitude are both present, in range and not 0,0. Later syncs never take coordinates from the Software: its own lookup is disabled, so after an edit its coordinates can belong to the old address.
- **Stand-in addresses.** The Software marks a bowler outside the US with ZIP `99999` (stored as `99999` or `999999999`, usually Granby, CT) and the real address in line 1. The import builds the real address from line 1. 18 bowlers have one today; the dry run lists all 18 for review by hand, and any it cannot read are entered by hand before the import is committed. After the import, a stand-in never replaces the website's address. The website keeps the last synced Software text (normalized) beside the address. For a stand-in row the sync compares with that text, not with the website's address; if it changed, staff get an alert, the saved text takes the new value (so the alert fires once), and staff update the website by hand.
- An address or email that cannot be read is reported to staff, and the rest of the bowler still saves.
- A row whose street, city and ZIP are all blank is **blank**, even with a state: that is how the Software stores every deceased bowler. Any other partly blank row is unreadable. State codes are trimmed and upper-cased before matching.
- An update from the Software keeps the website's nickname unless the Software supplies one. (Fixes `UpdateBowlerSyncJob`, which clears it today; `BowlerWeeklySyncJob` already has the fallback.)
- New, update, weekly sync and both membership jobs build and update bowlers through `LegacyBowlerMapping` and `ApplyLegacyUpdate`, so one piece of code decides.
- Alerts and logs name legacy bowler IDs and the reason. They never carry an address or an email.

### Deceased mark

- `Bowler.IsDeceased` goes **one way**: the import and the sync set it and never clear it. The Software calls marking "an irreversible action", and a later save in the Software drops the mark by mistake (`BowlerEntityMapper.Map(bom)` never copies `Deceased`), so a cleared mark from the Software is not trusted. Once a bowler is deceased, the sync takes no address or email for them from any row, marked or not.
- **`Bowler.MarkDeceased()`** clears the email, reduces the address to region and country (no coordinates), and clears `LegacyAddressText` (it holds the full street). The city is not kept: the Software has already erased it for every bowler marked so far, so keeping it for new marks only would leave uneven data. #304 counts members by state, which still works.
- A deceased bowler with no website address gets a region-only address from the Software's state, so #304 can count them. A stand-in row gives none, since its state is Granby's.
- **Date of birth is kept.** Once a bowler is deceased (on the website, or in the row being applied), a blank birth date from the Software never replaces the website's. The Senior, Super Senior and Youth Bowler of the Year races compute age from it live for every past season, so clearing it would change past races. The later mark-deceased release can revisit this.
- **Delivery.** The Software's `Deceased()` changes no timestamp and calls nothing, so the weekly sync also reads every `Deceased = 1` row on each run (a re-read row writes nothing). A separate Software change (prompt in this plan) makes `Deceased()` stamp the audit and call the existing `/legacy/bowlers/update`, and makes later saves keep the mark and the birth date. *Supersedes* `docs/plans/software-backdoor-weekly-sync.md`, which ruled out a Software change for `Deceased()`.
- The Software reuses `/legacy/bowlers/update`. No separate deceased endpoint: the update job already reads the whole row, so one path decides.

### Where deceased bowlers come back

Filter each query by name. No global EF query filter: it would drop deceased bowlers from results, titles and the Hall of Fame.

| Where | What it does | Deceased? | Change in this plan |
| --- | --- | --- | --- |
| `GET /bowlers` (`SearchBowlers`), team eligibility picker | Public search to build a team | **No** | Filter |
| `GET /bowlers`, Series point list Add | Admin search, same endpoint | **No** | Same filter |
| `ListEligibleBowlers` | Public list of who may enter an upcoming Invitational | **No** | Filter |
| `ListStageResults`, stage override Add | Admin picks from a stage's results (website and historical results); only this picker uses the endpoint | **No** | Filter |
| `CreateStageOverride` (kind Add) | Saves the pick | **No** | Refuse with 422 |
| `ReplaceFinalist` (incoming bowler) | Admin picks a replacement from the Series rail | **No** | Refuse with 422 (the rail still lists them; hiding them is a UI follow-up) |
| `CreateStageOverride` (kind Clear), point list Clear, `ReplaceFinalist` outgoing | Removes a bowler already there | Yes | None |
| `CheckTeamEligibility` | Look up an ID already chosen | Yes | None |
| `CreatePointsListOverride` kind Add (added at pull request review) | A pick | No | Refused with 422 `Series.Bowler.NotSelectable` |
| Series advancement computation (`ReadForTournamentsAsync`, `ReadHistoricalAsync`) | Computes who advanced | Yes | None |
| Season stats search, champions, bowler titles | History | Yes | None |
| Hall of Fame points, inductions, points detail | History and candidates | Yes | None |
| Hall of Fame induction sync | Adds a Hall of Famer by legacy ID | Yes | None |
| Every other `/legacy` job and stats job | Matches by legacy ID | Yes | None |
| *Future:* add a Hall of Famer on the website | Admin search | Yes, on its own protected route; never an `includeDeceased` option on public `GET /bowlers`, which would let anyone learn who has died | Note only |
| *Future:* #295 address verification | Staff work list | No: a region-only address can never be verified | Note only |
| *Future:* #304 not renewed | Staff list | No | Note only |
| *Future:* #297 1099 | Earnings | Left out and listed with the reason | Note only |

Every new bowler search or picker must decide whether deceased bowlers come back. `docs/learnings/backend.md` gets this rule and the table; `CLAUDE.md` gets one line.

### Classification

- `Address`, `EmailAddress` and the saved Software address text: `[PersonalData]` (masked to the first character in logs and audits), matching `ApplicationUser.Email`. `AuditColumnClassification` passes a complex property's attribute down to every column under it, so `[PersonalData]` on `Address` covers street through longitude.
- `IsDeceased`: `[PrivateData]` (erased), since a masked `T***` still shows the value.
- No contract or endpoint response gains these fields. `BowlerContactExposureTests` (like `HashExposureTests`) enforces it.

### Defaults taken (correct any of these)

- A refused pick returns `Error.Validation` (422) with code `Series.Bowler.NotSelectable` and a neutral message, "This bowler cannot be chosen." Retry test: resending later never succeeds, since the mark is permanent, so it is not a 409. The code follows the three-segment `Series.*` codes already in `SeriesAdvancementErrors` rather than ADR-0004's two-segment form.
- Emails compare case-insensitively; the stored value is the Software's text, trimmed.
- The saved Software address text is kept for every synced bowler, not only stand-ins. Product owner (2026-12-01): kept reluctantly, as storage only. `LegacyAddressText` is never displayed, never returned by any endpoint, and is dropped with the rest of `/legacy` at Software sunset.
- `NewBowlerSyncJob` switches to `LegacyBowlerMapping.CreateBowler`, so it also gains quoted-nickname parsing, which it lacks today.
- The import takes coordinates by #294's rule even when the Software's `Verified` flag is 0. The dry run counts those rows so the product owner can change the rule before committing.
- The membership jobs (`BowlerMembershipSyncJob`, `BowlerMembershipWeeklySyncJob`) create a missing bowler with address, email and mark, and log contact problems without an alert. The bowler sync's own alert reports them.
- New and update jobs alert before saving, so a retry still reports. The weekly job alerts once at the end of the run, after saving; if that post fails and Hangfire retries, a stand-in's change is already stored and its alert is lost. Accepted: every contact problem is also logged per bowler when it is found.
- The staff help pages for Series (`series-payouts.md`, `series-advancement.md`) say deceased bowlers are not listed or cannot be picked, naming death as the reason. Only staff holding Series permissions read them. Public help says nothing.
- If the Software erased a deceased stand-in bowler's ZIP, the row cannot be told from a normal one, so a website bowler with no address would get the stand-in's state (CT). Accepted as rare; the import report lists every deceased bowler whose Software state is CT with a blank street, for review.

## Phase 1: API

Code draft. Paths are from the repository root. Diff blocks (`+`/`-`) show changes to existing files; full blocks are new files or whole members.

### Domain layer

#### `src/Neba.Api/Features/Bowlers/Domain/Bowler.cs`

```csharp
+using Neba.Api.Contacts.Domain;

 /// <remarks>
-/// The current implementation is minimal, focused on website display needs. The bowler owns its memberships
-/// (see <see cref="AddMembership"/>). Additional properties for member management (contact details) will be
-/// added when migrating from the organization management software.
+/// The bowler owns its memberships (see <see cref="AddMembership"/>). Address, email and the deceased mark come from
+/// the organization management software through the <c>/legacy</c> sync. A deceased bowler stays in history but is
+/// left out of searches and pickers.
 /// </remarks>

+    /// <summary>Gets the bowler's mailing address; null until known. Verified when it has coordinates.</summary>
+    [PersonalData]
+    public Address? Address { get; internal set; }
+
+    /// <summary>Gets the bowler's email address; null until known.</summary>
+    [PersonalData]
+    public EmailAddress? EmailAddress { get; internal set; }
+
+    /// <summary>Gets whether the bowler is deceased. Set once by <see cref="MarkDeceased"/>; never cleared.</summary>
+    [PrivateData]
+    public bool IsDeceased { get; private set; }
+
+    /// <summary>Gets the last address text synced from the organization management software, normalized. Sync use only; removed at Software sunset.</summary>
+    [PersonalData]
+    public string? LegacyAddressText { get; internal set; }

+    /// <summary>
+    /// Marks the bowler deceased: clears the email, keeps only the address's region and country (no coordinates) and
+    /// clears the synced address text. Does nothing when already marked.
+    /// </summary>
+    public void MarkDeceased()
+    {
+        if (IsDeceased)
+        {
+            return;
+        }
+
+        IsDeceased = true;
+        EmailAddress = null;
+        Address = Address?.ToRegionOnly();
+        LegacyAddressText = null;
+    }
```

`[PersonalData]` and `[PrivateData]` live in `Neba.Api.Contracts.Compliance` (already imported by `Bowler.cs`) and allow `Property`.

#### `src/Neba.Api/Contacts/Domain/Address.cs`

```csharp
+    /// <summary>A copy with only the region and country; for a deceased bowler. Coordinates are cleared.</summary>
+    internal Address ToRegionOnly()
+        => this with
+        {
+            Street = string.Empty,
+            Unit = null,
+            City = string.Empty,
+            PostalCode = string.Empty,
+            Coordinates = null
+        };
+
+    /// <summary>A region-only address in <paramref name="state"/>; for a deceased bowler with no address.</summary>
+    internal static Address CreateRegionOnly(UsState state)
+    {
+        ArgumentNullException.ThrowIfNull(state);
+
+        return new Address { Region = state.Value, Country = Country.UnitedStates };
+    }
+
+    /// <summary>A region-only address in <paramref name="province"/>; for a deceased bowler with no address.</summary>
+    internal static Address CreateRegionOnly(CanadianProvince province)
+    {
+        ArgumentNullException.ThrowIfNull(province);
+
+        return new Address { Region = province.Value, Country = Country.Canada };
+    }
```

`UsState` and `CanadianProvince` are `SmartEnum<T, string>` whose `Value` is the two-letter code; the lists share no codes. A region-only address stores `""` in the not-null street, city and postal code columns, so EF reads it back as present, not null.

#### `src/Neba.Api/Features/Series/Domain/SeriesAdvancementErrors.cs`

```csharp
+    /// <summary>A pick of a bowler who can never be chosen (deceased). Neutral wording: the reason is not shown.</summary>
+    public static readonly Error BowlerNotSelectable = Error.Validation(
+        code: "Series.Bowler.NotSelectable",
+        description: "This bowler cannot be chosen.");
```

Validation errors already reach 422: `SeriesAdvancementResultSender` hands them to `SeriesMutationResultSender`, and both `CreateStageOverrideEndpoint` and `ReplaceFinalistEndpoint` declare 422. No endpoint change.

### Database layer

#### `src/Neba.Api/Database/Configurations/BowlerConfiguration.cs`

Insert after the `UsbcId` index:

```csharp
        // Optional: every address column is nullable. Coordinates stay optional too (an address with coordinates is verified).
        // Keeps the default column names; region and postal_code are not renamed to state, since a bowler's address can be Canadian.
        builder.HasAddress(bowler => bowler.Address);

        builder.HasEmailAddress(bowler => bowler.EmailAddress);

        // False is the CLR default, so HasDefaultValue(false) is safe and fills existing rows. Private setter; EF maps it by convention.
        builder.Property(bowler => bowler.IsDeceased)
            .HasDefaultValue(false)
            .IsRequired();

        // Normalized Software address text. Never displayed or returned; dropped with /legacy at Software sunset.
        builder.Property(bowler => bowler.LegacyAddressText)
            .HasMaxLength(150)
            .IsRequired(false);
```

The snake-case convention names `is_deceased` and `legacy_address_text`. `HasDefaultValue(false)` copies `SeriesConfiguration.PointsListIsStale`. No column clashes with the `Name` owned type.

#### Migration `AddBowlerContactAndDeceased`

Generate it (run in `src/Neba.Api`; the connection string is a dummy, per the `add-ef-migration` skill):

```bash
ConnectionStrings__bowlneba="Host=x;Database=x" dotnet ef migrations add AddBowlerContactAndDeceased --context AppDbContext --output-dir Database/Migrations
```

Expected `Up`, with the calls reordered by hand into this order (columns by meaning, not as EF lists them; `Down` drops the same eleven columns in the same order):

```csharp
migrationBuilder.AddColumn<string>(name: "street", schema: "app", table: "bowlers", type: "character varying(100)", maxLength: 100, nullable: true);
migrationBuilder.AddColumn<string>(name: "unit", schema: "app", table: "bowlers", type: "character varying(50)", maxLength: 50, nullable: true);
migrationBuilder.AddColumn<string>(name: "city", schema: "app", table: "bowlers", type: "character varying(50)", maxLength: 50, nullable: true);
migrationBuilder.AddColumn<string>(name: "region", schema: "app", table: "bowlers", type: "character(2)", fixedLength: true, maxLength: 2, nullable: true);
migrationBuilder.AddColumn<string>(name: "postal_code", schema: "app", table: "bowlers", type: "character varying(10)", maxLength: 10, nullable: true);
migrationBuilder.AddColumn<string>(name: "country", schema: "app", table: "bowlers", type: "character(2)", fixedLength: true, maxLength: 2, nullable: true);
migrationBuilder.AddColumn<double>(name: "latitude", schema: "app", table: "bowlers", type: "double precision", nullable: true);
migrationBuilder.AddColumn<double>(name: "longitude", schema: "app", table: "bowlers", type: "double precision", nullable: true);
migrationBuilder.AddColumn<string>(name: "legacy_address_text", schema: "app", table: "bowlers", type: "character varying(150)", maxLength: 150, nullable: true);
migrationBuilder.AddColumn<string>(name: "email_address", schema: "app", table: "bowlers", type: "character varying(255)", maxLength: 255, nullable: true);
migrationBuilder.AddColumn<bool>(name: "is_deceased", schema: "app", table: "bowlers", type: "boolean", nullable: false, defaultValue: false);
```

Check the generated files; stop and report if any check fails:

- `is_deceased` has `nullable: false, defaultValue: false`; in the snapshot, `ValueGeneratedOnAdd().HasDefaultValue(false)`.
- `region` and `country` are `character(2)` with `fixedLength: true`.
- Every address and email column is `nullable: true` (they match Sponsor's `business_*` columns in `App_Init`). A `nullable: false` means the optional complex property was read as required.
- No `AlterColumn` on `sponsors` or `bowling_centers`.
- The snapshot's Bowler `Address` block has no `b1.IsRequired()` and no `b2.IsRequired()` on `Coordinates`.
- The global `dotnet ef` is 11.0.0 while the packages are 10.0.15. A version warning or a `ProductVersion` other than `10.0.15` in the designer or snapshot means stop and report.

No backfill (the LINQPad import fills the columns) and no index. The migration adds columns, so it can never ship through `hotfix.yml`.

### Legacy sync layer

#### `src/Neba.Api/Legacy/Bowlers/LegacyBowlerRow.cs` (new; delete the record from `NewBowler.cs`)

Dapper builds a positional record through its constructor, matching column names in constructor order, so the shared column list fixes both the list and the order. Do not confuse this with `Neba.Api.Legacy.Tournaments.Stats.LegacyBowlerRow`, which is unaffected.

```csharp
namespace Neba.Api.Legacy.Bowlers;

/// <summary>A row of the Software's Bowlers table. Select it with <see cref="SelectColumns"/> only.</summary>
internal sealed record LegacyBowlerRow(
    int Id,
    string FirstName,
    string? MiddleInitial,
    string LastName,
    string? Suffix,
    int Gender,
    DateTime? DateOfBirth,
    string? UsbcId,
    string? Street,
    string? City,
    string? State,
    string? Zip,
    string? Email,
    bool Deceased)
{
    /// <summary>
    /// The column list for every query that reads this row. Dapper matches the constructor by name and position,
    /// so the order here must match the record's parameters.
    /// </summary>
    internal const string SelectColumns = """
        Id,
        FirstName,
        MiddleInitial,
        LastName,
        Suffix,
        Gender,
        DateOfBirth,
        UsbcId,
        MailingAddress_Street AS Street,
        MailingAddress_City AS City,
        MailingAddress_State AS State,
        MailingAddress_Zip AS Zip,
        Email,
        Deceased
        """;
}
```

All five readers (`NewBowler.cs`, `UpdateBowler.cs`, `BowlerWeeklySyncJob.cs`, `BowlerMembershipSyncJob.cs`, `BowlerMembershipWeeklySyncJob.cs`) use it:

```csharp
        var row = await legacyConnection.QuerySingleOrDefaultAsync<LegacyBowlerRow>(
            $"""
            SELECT
                {LegacyBowlerRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id = @Id
            """,
            new { Id = legacyBowlerId });
```

`BowlerMembershipWeeklySyncJob` keeps `WHERE Id IN @Ids`. If an analyzer flags the interpolated SQL, fall back to `"SELECT " + LegacyBowlerRow.SelectColumns + " FROM Bowlers WHERE Id = @Id"`.

#### `src/Neba.Api/Legacy/Bowlers/LegacyContactMapping.cs` (new)

```csharp
using System.Text.RegularExpressions;

using ErrorOr;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Legacy.Bowlers;

internal enum LegacyAddressKind
{
    Blank,
    StandIn,
    Readable,
    Unreadable
}

/// <summary>A Software address as read: the address when readable, and the normalized one-line text unless blank.</summary>
internal sealed record LegacyAddressRead(LegacyAddressKind Kind, Address? Address, string? Text);

internal enum LegacyEmailKind
{
    Blank,
    Valid,
    Invalid
}

internal sealed record LegacyEmailRead(LegacyEmailKind Kind, EmailAddress? EmailAddress);

// Reads a Software row's address and email. Pure: no database, no logging.
internal static partial class LegacyContactMapping
{
    private static readonly LegacyAddressRead BlankAddress = new(LegacyAddressKind.Blank, null, null);
    private static readonly LegacyEmailRead BlankEmail = new(LegacyEmailKind.Blank, null);
    private static readonly LegacyEmailRead InvalidEmail = new(LegacyEmailKind.Invalid, null);

    public static LegacyAddressRead ReadAddress(LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        // Blank means street, city and ZIP all blank. A state alone is blank too: the Software leaves only the state
        // on a deceased bowler. Any other gap (a street with no city, say) is unreadable.
        if (string.IsNullOrWhiteSpace(row.Street) && string.IsNullOrWhiteSpace(row.City) && string.IsNullOrWhiteSpace(row.Zip))
        {
            return BlankAddress;
        }

        var text = Normalize(row);

        if (IsStandIn(row.Zip))
        {
            return new LegacyAddressRead(LegacyAddressKind.StandIn, null, text);
        }

        // The Software's Street holds street and unit together, so Unit stays null.
        var street = row.Street?.Trim() ?? string.Empty;
        var city = row.City?.Trim() ?? string.Empty;
        var zip = row.Zip?.Trim() ?? string.Empty;
        var code = StateCode(row.State);

        if (code is not null && UsState.TryFromValue(code, out var state))
        {
            return ToRead(Address.Create(street, null, city, state, zip), text);
        }

        if (code is not null && CanadianProvince.TryFromValue(code, out var province))
        {
            return ToRead(Address.Create(street, null, city, province, zip), text);
        }

        // Neither a US state nor a Canadian province: the country cannot be known.
        return new LegacyAddressRead(LegacyAddressKind.Unreadable, null, text);
    }

    /// <summary>
    /// A region-only address from the Software's state, for a deceased bowler with none. Null when the state is not a
    /// US state or Canadian province, or the row is a stand-in (its state is the stand-in's, not the bowler's).
    /// </summary>
    public static Address? ReadRegionOnly(LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        var code = StateCode(row.State);
        if (code is null || IsStandIn(row.Zip))
        {
            return null;
        }

        if (UsState.TryFromValue(code, out var state))
        {
            return Address.CreateRegionOnly(state);
        }

        return CanadianProvince.TryFromValue(code, out var province) ? Address.CreateRegionOnly(province) : null;
    }

    public static LegacyEmailRead ReadEmail(LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (string.IsNullOrWhiteSpace(row.Email))
        {
            return BlankEmail;
        }

        // Stored as the Software's text, trimmed.
        var email = EmailAddress.Create(row.Email.Trim());

        return email.IsError ? InvalidEmail : new LegacyEmailRead(LegacyEmailKind.Valid, email.Value);
    }

    /// <summary>The one-line form of a Software row's address.</summary>
    public static string Normalize(LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return Normalize(row.Street, row.City, row.State, row.Zip);
    }

    /// <summary>The one-line form of a website address; street and unit are joined, as the Software stores them.</summary>
    public static string Normalize(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        return Normalize($"{address.Street} {address.Unit}", address.City, address.Region, address.PostalCode);
    }

    // Upper case, single spaces, postal code letters and digits only, so case, spacing and ZIP punctuation never read
    // as a change. Each part is cleaned before joining, so a trailing space cannot shift a separator.
    private static string Normalize(string? street, string? city, string? region, string? postalCode)
        => $"{Clean(street)}, {Clean(city)}, {Clean(region)} {PostalCharacters(postalCode)}".TrimEnd();

    private static string Clean(string? value)
        => value is null ? string.Empty : Whitespace().Replace(value, " ").Trim().ToUpperInvariant();

    private static string PostalCharacters(string? value)
        => value is null ? string.Empty : string.Concat(value.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();

    private static string? StateCode(string? state)
        => string.IsNullOrWhiteSpace(state) ? null : state.Trim().ToUpperInvariant();

    // The Software marks a bowler outside the US with ZIP 99999 (stored as 99999 or 999999999) and the real address in line 1.
    private static bool IsStandIn(string? zip)
        => PostalCharacters(zip) is "99999" or "999999999";

    private static LegacyAddressRead ToRead(ErrorOr<Address> address, string text)
        => address.IsError
            ? new LegacyAddressRead(LegacyAddressKind.Unreadable, null, text)
            : new LegacyAddressRead(LegacyAddressKind.Readable, address.Value, text);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
```

The normalized text has the form `STREET, CITY, ST POSTAL`: at most 50 + 50 + 2 + 9 plus separators, within the 150-character column.

#### `src/Neba.Api/Legacy/Bowlers/LegacyBowlerMapping.cs`

```csharp
+using Neba.Api.Contacts.Domain;

+/// <summary>Why the sync could not apply part of a Software row's contact details.</summary>
+internal enum LegacyContactProblem
+{
+    AddressUnreadable,
+    EmailInvalid,
+    StandInChanged,
+    StandInWithoutAddress
+}
+
+internal sealed record LegacyContactResult(bool Changed, IReadOnlyList<LegacyContactProblem> Problems);
+
+internal sealed record LegacyCreatedBowler(Bowler Bowler, IReadOnlyList<LegacyContactProblem> ContactProblems);

 internal static class LegacyBowlerMapping
 {
     ...
-    public static ErrorOr<Bowler> CreateBowler(LegacyBowlerRow row, ILogger logger)
+    // Builds a new Bowler from a Software row: gender, date of birth, suffix, quoted nickname, then address, email and
+    // mark (ApplyContact). Logs an unmapped suffix and each contact problem; the caller logs a returned error and alerts.
+    public static ErrorOr<LegacyCreatedBowler> CreateBowler(LegacyBowlerRow row, ILogger logger)
     {
         ... (unchanged up to CreateFromLegacy)
-        return Bowler.CreateFromLegacy(
+        var bowler = Bowler.CreateFromLegacy(
             ...same args...);
+
+        if (bowler.IsError)
+        {
+            return bowler.Errors;
+        }
+
+        var contact = ApplyContact(bowler.Value, row);
+        LogContactProblems(logger, row.Id, contact.Problems);
+
+        return new LegacyCreatedBowler(bowler.Value, contact.Problems);
     }

+    // Applies a Software row's address, email and deceased mark. The mark goes one way and is applied first; once
+    // marked, contact details are no longer taken from the Software, and a marked bowler with no address gets the
+    // Software's region. A blank value never removes the website's.
+    public static LegacyContactResult ApplyContact(Bowler bowler, LegacyBowlerRow row)
+    {
+        ArgumentNullException.ThrowIfNull(bowler);
+        ArgumentNullException.ThrowIfNull(row);
+
+        var changed = false;
+
+        // A cleared mark in the Software is not trusted (a later save there drops it), so nothing here un-marks.
+        if (row.Deceased && !bowler.IsDeceased)
+        {
+            bowler.MarkDeceased();
+            changed = true;
+        }
+
+        if (bowler.IsDeceased)
+        {
+            if (bowler.Address is null && LegacyContactMapping.ReadRegionOnly(row) is { } regionOnly)
+            {
+                bowler.Address = regionOnly;
+                changed = true;
+            }
+
+            return new LegacyContactResult(changed, []);
+        }
+
+        List<LegacyContactProblem> problems = [];
+        changed |= ApplyAddress(bowler, row, problems);
+        changed |= ApplyEmail(bowler, row, problems);
+
+        return new LegacyContactResult(changed, problems);
+    }
+
+    public static void LogContactProblems(ILogger logger, int legacyBowlerId, IReadOnlyList<LegacyContactProblem> problems)
+    {
+        foreach (var problem in problems)
+        {
+            logger.LogLegacyContactProblem(legacyBowlerId, problem);
+        }
+    }
+
+    private static bool ApplyAddress(Bowler bowler, LegacyBowlerRow row, List<LegacyContactProblem> problems)
+    {
+        var read = LegacyContactMapping.ReadAddress(row);
+
+        if (read.Kind == LegacyAddressKind.Blank)
+        {
+            return false;
+        }
+
+        if (read.Kind == LegacyAddressKind.Unreadable)
+        {
+            // The saved text stays as the last address applied, so it is not updated here.
+            problems.Add(LegacyContactProblem.AddressUnreadable);
+            return false;
+        }
+
+        if (read.Kind == LegacyAddressKind.StandIn)
+        {
+            // A stand-in never replaces the website's address. It is compared with the last synced text, and staff
+            // update the website by hand. No saved text with an address present counts as changed.
+            if (bowler.Address is null)
+            {
+                problems.Add(LegacyContactProblem.StandInWithoutAddress);
+            }
+            else if (!string.Equals(bowler.LegacyAddressText, read.Text, StringComparison.Ordinal))
+            {
+                problems.Add(LegacyContactProblem.StandInChanged);
+            }
+
+            return SetLegacyAddressText(bowler, read.Text);
+        }
+
+        var changed = SetLegacyAddressText(bowler, read.Text);
+
+        if (bowler.Address is not null
+            && string.Equals(LegacyContactMapping.Normalize(bowler.Address), read.Text, StringComparison.Ordinal))
+        {
+            return changed;
+        }
+
+        // A new Address carries no coordinates, so a changed address is no longer verified.
+        bowler.Address = read.Address;
+        return true;
+    }
+
+    private static bool ApplyEmail(Bowler bowler, LegacyBowlerRow row, List<LegacyContactProblem> problems)
+    {
+        var read = LegacyContactMapping.ReadEmail(row);
+
+        if (read.Kind == LegacyEmailKind.Invalid)
+        {
+            problems.Add(LegacyContactProblem.EmailInvalid);
+            return false;
+        }
+
+        if (read.EmailAddress is not { } email
+            || string.Equals(bowler.EmailAddress?.Value, email.Value, StringComparison.OrdinalIgnoreCase))
+        {
+            return false;
+        }
+
+        bowler.EmailAddress = email;
+        return true;
+    }
+
+    private static bool SetLegacyAddressText(Bowler bowler, string? text)
+    {
+        if (string.Equals(bowler.LegacyAddressText, text, StringComparison.Ordinal))
+        {
+            return false;
+        }
+
+        bowler.LegacyAddressText = text;
+        return true;
+    }
 }

+internal static partial class LegacyBowlerMappingLogMessages
+{
+    [LoggerMessage(
+        Level = LogLevel.Warning,
+        Message = "Legacy bowler {LegacyBowlerId} has contact problem {Problem}; the website kept its own value.")]
+    public static partial void LogLegacyContactProblem(this ILogger logger, int legacyBowlerId, LegacyContactProblem problem);
+}
```

The log carries only the ID and an enum value, so no redaction attribute is needed.

#### `src/Neba.Api/Legacy/Bowlers/LegacyContactAlerts.cs` (new)

```csharp
using System.Globalization;

using Neba.Api.Discord;

namespace Neba.Api.Legacy.Bowlers;

// The staff alert for contact problems. Names legacy bowler IDs and the reason only, never an address or email.
internal static class LegacyContactAlerts
{
    public const string Title = "Bowler contact details need a person";

    public const string Body =
        "The website kept its own address or email for these legacy bowlers; the rest of each bowler saved. "
        + "AddressUnreadable: fix the address in the Software. EmailInvalid: fix the email in the Software. "
        + "StandInChanged: the ZIP 99999 address changed in the Software; update the website by hand. "
        + "StandInWithoutAddress: the Software has a ZIP 99999 address and the website has none; enter it by hand.";

    public static DiscordAlert Create(int legacyBowlerId, IReadOnlyList<LegacyContactProblem> problems)
    {
        var fields = new Dictionary<string, string>();
        AddFields(fields, [.. problems.Select(problem => (legacyBowlerId, problem))]);

        return new DiscordAlert(DiscordAlertSeverity.Warning, Title, Body, fields);
    }

    // One field per reason, listing the legacy bowler IDs.
    public static void AddFields(
        IDictionary<string, string> fields, IReadOnlyCollection<(int LegacyBowlerId, LegacyContactProblem Problem)> issues)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(issues);

        foreach (var group in issues.GroupBy(issue => issue.Problem).OrderBy(group => group.Key))
        {
            fields[group.Key.ToString()] = DiscordFieldFormatter.JoinLines(
                [.. group.Select(issue => issue.LegacyBowlerId).Distinct().Order()
                    .Select(id => id.ToString(CultureInfo.InvariantCulture))]);
        }
    }
}
```

#### `src/Neba.Api/Legacy/Bowlers/UpdateBowler.cs`

`ApplyLegacyUpdate` now takes the whole row and returns whether anything changed; the weekly job calls it too, replacing its own compare-before-apply.

```csharp
+using Neba.Api.Discord;

 internal static class UpdateBowler
 {
     extension(Bowler bowler)
     {
-        public void ApplyLegacyUpdate(Name name, Gender? gender = null, DateOnly? dateOfBirth = null, string? usbcId = null)
-        { ... }
+        /// <summary>
+        /// Applies a Software row: name, gender, birth date, USBC ID, then contact details and the deceased mark.
+        /// Changes only what differs. On a name error nothing is applied.
+        /// </summary>
+        public ErrorOr<LegacyContactResult> ApplyLegacyUpdate(LegacyBowlerRow row, ILogger logger)
+        {
+            ArgumentNullException.ThrowIfNull(row);
+            ArgumentNullException.ThrowIfNull(logger);
+
+            var suffix = LegacyBowlerMapping.MapSuffix(row.Suffix);
+            if (suffix is null && !string.IsNullOrWhiteSpace(row.Suffix))
+            {
+                logger.LogLegacySuffixUnmapped(row.Id, row.Suffix);
+            }
+
+            var (firstName, nickname) = row.FirstName.ExtractQuotedNickname();
+
+            // The Software has no nickname field, so a name without quotes says nothing about the nickname.
+            nickname ??= bowler.Name.Nickname;
+
+            var name = Name.Create(firstName, row.LastName, row.MiddleInitial, suffix, nickname);
+            if (name.IsError)
+            {
+                return name.Errors;
+            }
+
+            var gender = LegacyBowlerMapping.MapGender(row.Gender);
+
+            // A blank Software value is not a removal: keep the ID the website already has.
+            var usbcId = LegacyBowlerMapping.MapUsbcId(row.UsbcId) ?? bowler.UsbcId;
+
+            // Past age-based races read a deceased bowler's birth date, so a blank one never clears it. The row's own
+            // mark counts: the update that brings the mark can also bring the Software's erased birth date.
+            var dateOfBirth = LegacyBowlerMapping.MapDateOfBirth(row.DateOfBirth);
+            if (dateOfBirth is null && (bowler.IsDeceased || row.Deceased))
+            {
+                dateOfBirth = bowler.DateOfBirth;
+            }
+
+            var changed = false;
+
+            // Name is owned: assigning an equal new instance would still write, so assign only on a change.
+            if (bowler.Name != name.Value)
+            {
+                bowler.Name = name.Value;
+                changed = true;
+            }
+
+            if (bowler.Gender != gender)
+            {
+                bowler.Gender = gender;
+                changed = true;
+            }
+
+            if (bowler.DateOfBirth != dateOfBirth)
+            {
+                bowler.DateOfBirth = dateOfBirth;
+                changed = true;
+            }
+
+            if (!string.Equals(bowler.UsbcId, usbcId, StringComparison.Ordinal))
+            {
+                bowler.UsbcId = usbcId;
+                changed = true;
+            }
+
+            var contact = LegacyBowlerMapping.ApplyContact(bowler, row);
+            LegacyBowlerMapping.LogContactProblems(logger, row.Id, contact.Problems);
+
+            return contact with { Changed = changed || contact.Changed };
+        }
     }
 }

 internal sealed class UpdateBowlerSyncJob(
     AppDbContext db,
     IDbConnection legacyConnection,
     IFusionCache cache,
+    IManualInterventionNotifier manualInterventionNotifier,
     ILogger<UpdateBowlerSyncJob> logger)
 {
     public async Task SyncAsync(int legacyBowlerId, CancellationToken ct)
     {
         ...
-        (inline SELECT Id, FirstName, ... UsbcId)
+        (SELECT {LegacyBowlerRow.SelectColumns} FROM Bowlers WHERE Id = @Id)
         ...
         if (existing is null)
         {
             logger.LogLegacyBowlerNotSyncedYetForUpdate(legacyBowlerId);
             var created = LegacyBowlerMapping.CreateBowler(row, logger);
             if (created.IsError) { ...unchanged... }

+            await NotifyContactProblemsAsync(legacyBowlerId, created.Value.ContactProblems, ct);
-            await db.Set<Bowler>().AddAsync(created.Value, ct);
+            await db.Set<Bowler>().AddAsync(created.Value.Bowler, ct);
             ...
         }

-        var gender = ...; var dateOfBirth = ...; var suffix = ...; (suffix log) var (firstName, nickname) = ...;
-        var name = Name.Create(...); if (name.IsError) {...}
-        existing.ApplyLegacyUpdate(name.Value, gender, dateOfBirth, LegacyBowlerMapping.MapUsbcId(row.UsbcId));
+        var applied = existing.ApplyLegacyUpdate(row, logger);
+
+        if (applied.IsError)
+        {
+            logger.LogLegacyBowlerUpdateFailed(legacyBowlerId, string.Join("; ", applied.Errors.Select(error => error.Description)));
+            return;
+        }
+
+        await NotifyContactProblemsAsync(legacyBowlerId, applied.Value.Problems, ct);

         db.Entry(existing).State = EntityState.Modified;   // unchanged: always saves, as today
         await db.SaveChangesAsync(ct);
         await cache.RemoveByTagAsync("neba:bowlers", token: ct);
     }

+    // Alert before saving. If the post fails, the retry still has everything to report; once saved, a stand-in's
+    // new text is stored and a retry would report nothing.
+    private Task NotifyContactProblemsAsync(int legacyBowlerId, IReadOnlyList<LegacyContactProblem> problems, CancellationToken ct)
+        => problems.Count == 0
+            ? Task.CompletedTask
+            : manualInterventionNotifier.NotifyAsync(LegacyContactAlerts.Create(legacyBowlerId, problems), ct);
 }
```

Delete `LogLegacySuffixUnmappedForUpdate`; `ApplyLegacyUpdate` uses `LogLegacySuffixUnmapped` (declared on `ILogger` in `NewBowler.cs`).

#### `src/Neba.Api/Legacy/Bowlers/NewBowler.cs`

```csharp
+using Neba.Api.Discord;

 internal sealed class NewBowlerSyncJob(
     AppDbContext db,
     IDbConnection legacyConnection,
+    IManualInterventionNotifier manualInterventionNotifier,
     ILogger<NewBowlerSyncJob> logger)
 {
     ...
-    (inline SELECT Id, FirstName, ... UsbcId)
+    (SELECT {LegacyBowlerRow.SelectColumns} FROM Bowlers WHERE Id = @Id)
     ...
-        var gender = ...; var dateOfBirth = ...;           (unused before the existing check)
         var existing = ...;  if (existing is not null) { ...unchanged... }

-        var suffix = ...; (suffix log) var bowler = Bowler.CreateFromLegacy(...);
-        if (bowler.IsError) {...}
-        await db.Set<Bowler>().AddAsync(bowler.Value, ct);
+        var created = LegacyBowlerMapping.CreateBowler(row, logger);
+
+        if (created.IsError)
+        {
+            logger.LogLegacyBowlerCreateFailed(legacyBowlerId, string.Join("; ", created.Errors.Select(e => e.Description)));
+            return;
+        }
+
+        // Alert before saving: once saved, a retry is a no-op (create-only) and the alert would be lost.
+        if (created.Value.ContactProblems.Count > 0)
+        {
+            await manualInterventionNotifier.NotifyAsync(
+                LegacyContactAlerts.Create(legacyBowlerId, created.Value.ContactProblems), ct);
+        }
+
+        await db.Set<Bowler>().AddAsync(created.Value.Bowler, ct);
         await db.SaveChangesAsync(ct);
 }
-internal sealed record LegacyBowlerRow(...);   (moved to LegacyBowlerRow.cs)
```

`LegacyBowlerExtensions.CreateFromLegacy` and `LogLegacySuffixUnmapped` stay in this file.

#### `src/Neba.Api/Legacy/Sync/BowlerWeeklySyncJob.cs`

```csharp
-            SELECT Id, ... UsbcId FROM Bowlers WHERE Audit_UpdatedTimestamp >= @Since ORDER BY Id
+            $"""
+            SELECT
+                {LegacyBowlerRow.SelectColumns}
+            FROM
+                Bowlers
+            WHERE
+                Audit_UpdatedTimestamp >= @Since
+                OR Deceased = 1
+            ORDER BY
+                Id
+            """
             // Deceased rows are read every run: the Software's Deceased() changes no timestamp.
             // The OR scans the table; a few thousand rows once a week is fine.

         var failedLegacyIds = new List<int>();
+        var contactIssues = new List<(int LegacyBowlerId, LegacyContactProblem Problem)>();

         foreach (var chunk in rows.Chunk(SaveBatchSize))
         {
-            var outcomes = await SaveChunkAsync(chunk, ct);
-            foreach (var (row, outcome) in outcomes) { switch ... }
+            foreach (var applied in await SaveChunkAsync(chunk, ct))
+            {
+                if (applied.Outcome == Outcome.Failed)
+                {
+                    // Nothing saved for this row, so its contact problems are dropped with it.
+                    failedLegacyIds.Add(applied.Row.Id);
+                    continue;
+                }
+
+                _ = applied.Outcome switch
+                {
+                    Outcome.Created => created++,
+                    Outcome.Updated => updated++,
+                    _ => unchanged++,
+                };
+
+                contactIssues.AddRange(applied.Problems.Select(problem => (applied.Row.Id, problem)));
+            }
         }
         ...
-        if (failedLegacyIds.Count > 0) { await ...NotifyAsync(new DiscordAlert(...)) }
+        if (failedLegacyIds.Count > 0 || contactIssues.Count > 0)
+        {
+            await manualInterventionNotifier.NotifyAsync(BuildAlert(failedLegacyIds, contactIssues), ct);
+        }
     }

+    // One end-of-run alert: failed rows (existing title and fields) plus contact problems grouped by reason.
+    private static DiscordAlert BuildAlert(
+        List<int> failedLegacyIds, List<(int LegacyBowlerId, LegacyContactProblem Problem)> contactIssues)
+    {
+        var fields = new Dictionary<string, string>();
+        var body = new List<string>();
+
+        if (failedLegacyIds.Count > 0)
+        {
+            fields["FailedBowlerCount"] = failedLegacyIds.Count.ToString(CultureInfo.InvariantCulture);
+            fields["LegacyBowlerIds"] = DiscordFieldFormatter.JoinLines(
+                [.. failedLegacyIds.Select(id => id.ToString(CultureInfo.InvariantCulture))]);
+            body.Add("These legacy bowlers could not be synced to the website (see the job log for each reason). Fix the data in the Software; next week's run picks them up.");
+        }
+
+        if (contactIssues.Count > 0)
+        {
+            LegacyContactAlerts.AddFields(fields, contactIssues);
+            body.Add(LegacyContactAlerts.Body);
+        }
+
+        return new DiscordAlert(
+            DiscordAlertSeverity.Warning,
+            failedLegacyIds.Count > 0 ? "Bowlers failed in weekly sync" : LegacyContactAlerts.Title,
+            string.Join(" ", body),
+            fields);
+    }

-    private async Task<List<(LegacyBowlerRow Row, Outcome Outcome)>> SaveChunkAsync(...)
+    private async Task<List<Applied>> SaveChunkAsync(LegacyBowlerRow[] chunk, CancellationToken ct)
         ... same body; retry path: results.Add(new Applied(row, Outcome.Failed, []));

-    private async Task<List<(LegacyBowlerRow Row, Outcome Outcome)>> ApplyAsync(...)
+    private async Task<List<Applied>> ApplyAsync(LegacyBowlerRow[] chunk, CancellationToken ct)
         ... return [.. chunk.Select(row => Apply(row, existingByLegacyId.GetValueOrDefault(row.Id)))];

-    private Outcome Apply(LegacyBowlerRow row, Bowler? existing) { ...own mapping and compare... }
+    private Applied Apply(LegacyBowlerRow row, Bowler? existing)
+    {
+        if (existing is null)
+        {
+            var created = LegacyBowlerMapping.CreateBowler(row, logger);
+
+            if (created.IsError)
+            {
+                logger.LogLegacyBowlerWeeklySyncFailed(row.Id, string.Join("; ", created.Errors.Select(error => error.Description)));
+                return new Applied(row, Outcome.Failed, []);
+            }
+
+            db.Set<Bowler>().Add(created.Value.Bowler);
+            return new Applied(row, Outcome.Created, created.Value.ContactProblems);
+        }
+
+        var applied = existing.ApplyLegacyUpdate(row, logger);
+
+        if (applied.IsError)
+        {
+            logger.LogLegacyBowlerWeeklySyncFailed(row.Id, string.Join("; ", applied.Errors.Select(error => error.Description)));
+            return new Applied(row, Outcome.Failed, []);
+        }
+
+        // Most of the window already matches, and every deceased row comes back each run: skip the no-op write and audit.
+        if (!applied.Value.Changed)
+        {
+            return new Applied(row, Outcome.Unchanged, applied.Value.Problems);
+        }
+
+        // Same owned-Name audit workaround as UpdateBowlerSyncJob.
+        db.Entry(existing).State = EntityState.Modified;
+        return new Applied(row, Outcome.Updated, applied.Value.Problems);
+    }
+
+    private sealed record Applied(LegacyBowlerRow Row, Outcome Outcome, IReadOnlyList<LegacyContactProblem> Problems);
```

Delete `LogLegacySuffixUnmappedForWeeklySync` (now unused).

#### Both membership jobs

`src/Neba.Api/Legacy/BowlerMemberships/BowlerMembershipSyncJob.cs` (`CreateBowlerAsync`) and `src/Neba.Api/Legacy/Sync/BowlerMembershipWeeklySyncJob.cs` (`ApplyAsync`):

```csharp
-            SELECT Id, ... UsbcId FROM Bowlers WHERE Id = @Id          (weekly: WHERE Id IN @Ids)
+            SELECT {LegacyBowlerRow.SelectColumns} FROM Bowlers WHERE Id = @Id   (weekly: WHERE Id IN @Ids)
 ...
-        return created.Value;
+        return created.Value.Bowler;          // weekly: Add(created.Value.Bowler); bowlers[id] = created.Value.Bowler;
```

`CreateBowler` already logs each contact problem under the job's logger; these jobs send no alert.

### Queries and handlers (deceased bowlers)

#### `src/Neba.Api/Features/Bowlers/SearchBowlers/SearchBowlersQueryHandler.cs`

```csharp
         return await appDbContext.Bowlers
             .AsNoTracking()
+            // Deceased bowlers cannot be picked (docs/learnings/backend.md, "Deceased bowlers").
+            .Where(bowler => !bowler.IsDeceased)
             .Where(bowler => EF.Functions.ILike(...)
```

The filter runs before `Take(MaxResults)`.

#### `src/Neba.Api/Features/Tournaments/ListEligibleBowlers/ListEligibleBowlersQueryHandler.cs`

```csharp
-            .Where(bowler => eligibleBowlerIds.Contains(bowler.Id))
+            .Where(bowler => !bowler.IsDeceased && eligibleBowlerIds.Contains(bowler.Id))
```

No new eviction: the cache descriptor (`CacheDescriptors.cs`, `Tournaments.EligibleBowlers`) carries `neba:bowlers`, which the bowler sync jobs already clear.

#### `src/Neba.Api/Features/Series/StageResultRowsReader.cs` (`ReadAsync` only)

`ReadAsync` feeds only `ListStageResults`. `ReadForTournamentsAsync` and `ReadHistoricalAsync` feed the advancement computation and keep deceased bowlers, so `ReadAsync` reads its historical branch with its own filtered query instead of calling `ReadHistoricalAsync`.

```csharp
+        // The pick list leaves out deceased bowlers; ReadForTournamentsAsync and ReadHistoricalAsync keep them for advancement.
         var rows = await appDbContext.Tournaments.AsNoTracking()
                 .Where(tournament => tournament.Id == stage.TournamentId)
-                .SelectMany(tournament => tournament.Results.Where(result => result.Place > 0))
+                .SelectMany(tournament => tournament.Results.Where(result => result.Place > 0 && !result.Bowler.IsDeceased))
         ...
         // The AnyAsync "website has results" check stays unfiltered: if every website result were deceased, a filtered
         // check would wrongly fall back to history.
-        var historical = await ReadHistoricalAsync(appDbContext, [stage.TournamentId], cancellationToken);
-        return [.. historical.Where(row => row.Place > 0).OrderBy(...)...];
+        var historical = await appDbContext.HistoricalTournamentResults.AsNoTracking()
+            .Where(result => result.Tournament.Id == stage.TournamentId && result.Place > 0 && !result.Bowler.IsDeceased)
+            .Select(result => new { BowlerId = result.Bowler.Id, BowlerName = result.Bowler.Name, Place = result.Place!.Value })
+            .ToListAsync(cancellationToken);
+
+        return [.. historical
+            .OrderBy(row => row.Place)
+            .ThenBy(row => row.BowlerName.LastName, StringComparer.OrdinalIgnoreCase)
+            .ThenBy(row => row.BowlerName.FirstName, StringComparer.OrdinalIgnoreCase)
+            .Select(row => new StageResultPickRow(row.BowlerId, row.BowlerName, row.Place))];
```

The ordering (place, then last name, then first name, ordinal ignoring case) is the one `ReadAsync` uses today. `Place` is `int?` on `HistoricalTournamentResult`; `result.Place > 0` drops nulls in SQL, as the old `Place ?? 0` then `> 0` did.

#### `src/Neba.Api/Features/Series/CreateStageOverride/CreateStageOverrideCommandHandler.cs`

```csharp
+using Microsoft.EntityFrameworkCore;
+using Neba.Api.Database;

-internal sealed class CreateStageOverrideCommandHandler(SeriesAdvancement advancement)
+internal sealed class CreateStageOverrideCommandHandler(AppDbContext appDbContext, SeriesAdvancement advancement)
 ...
         ArgumentNullException.ThrowIfNull(command);

+        // Checked before the Series lock: the mark is permanent, so no Series state makes this pick valid.
+        if (command.Kind == OverrideKind.Add
+            && await appDbContext.Bowlers.AnyAsync(bowler => bowler.Id == command.BowlerId && bowler.IsDeceased, cancellationToken))
+        {
+            return SeriesAdvancementErrors.BowlerNotSelectable;
+        }
```

#### `src/Neba.Api/Features/Series/ReplaceFinalist/ReplaceFinalistCommandHandler.cs`

```csharp
+using Microsoft.EntityFrameworkCore;
+using Neba.Api.Database;
+using Neba.Api.Features.Series.Domain;

 internal sealed class ReplaceFinalistCommandHandler(
-        SeriesAdvancement advancement, ILogger<ReplaceFinalistCommandHandler> logger)
+        AppDbContext appDbContext, SeriesAdvancement advancement, ILogger<ReplaceFinalistCommandHandler> logger)
 ...
         ArgumentNullException.ThrowIfNull(command);

+        // The rail still lists deceased bowlers (hiding them is a UI follow-up), so refuse here, before the Series lock.
+        if (await appDbContext.Bowlers.AnyAsync(
+                bowler => bowler.Id == command.IncomingBowlerId && bowler.IsDeceased, cancellationToken))
+        {
+            return SeriesAdvancementErrors.BowlerNotSelectable;
+        }
```

Both lookups go through the `ak_bowlers_domain_id` key and return a scalar, so no `AsNoTracking`. The context is the same scoped one `SeriesAdvancement` uses, and the calls run one after the other. Swapping a finalist back after the incoming bowler was marked deceased is refused too; that follows from the rule.

### Contracts

None. No request or response changes, and no change to `tests/e2e/mock-api/mock-api-server.ts`.

### Tests

#### Factories

`tests/Neba.TestFactory/Bowlers/BowlerFactory.cs`. `IsDeceased` has a private setter, so the factory marks through `MarkDeceased()`; `Create(address: x, isDeceased: true)` therefore gives a region-only address and no email, the only state the domain allows. `Create()` with no arguments still persists.

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Contact;

namespace Neba.TestFactory.Bowlers;

public static class BowlerFactory
{
    public static readonly Gender ValidGender = Gender.Male;
    public static readonly DateOnly ValidDateOfBirth = new(2000, 5, 1);
    public const bool ValidIsDeceased = false;

    public static Bowler Create(
        BowlerId? id = null,
        Name? name = null,
        int? websiteId = null,
        int? legacyId = null,
        Gender? gender = null,
        DateOnly? dateOfBirth = null,
        string? usbcId = null,
        Address? address = null,
        EmailAddress? emailAddress = null,
        string? legacyAddressText = null,
        bool? isDeceased = null)
    {
        var bowler = new Bowler
        {
            Id = id ?? BowlerId.New(),
            Name = name ?? NameFactory.Create(),
            WebsiteId = websiteId,
            LegacyId = legacyId,
            Gender = gender ?? ValidGender,
            DateOfBirth = dateOfBirth ?? ValidDateOfBirth,
            UsbcId = usbcId,
            Address = address,
            EmailAddress = emailAddress,
            LegacyAddressText = legacyAddressText
        };

        // IsDeceased has a private setter. Marking through the domain also reduces the address
        // to region and country and clears the email, the only state a deceased bowler can have.
        if (isDeceased ?? ValidIsDeceased)
        {
            bowler.MarkDeceased();
        }

        return bowler;
    }

    internal static IReadOnlyCollection<Bowler> Bogus(int count, Faker faker)
    {
        // ...existing body builds the list unchanged, then:

        // A second pass, so the values above stay what they were before contact details existed.
        foreach (var bowler in bowlers)
        {
            bowler.Address = faker.Random.Bool(0.8f) ? AddressFactory.BogusUs(faker) : null;
            bowler.EmailAddress = faker.Random.Bool(0.8f) ? EmailAddressFactory.Create(faker.Internet.Email()) : null;
        }

        return bowlers;
    }

    // public Bogus(int count, int? seed = null) unchanged
}
```

`Bogus` makes no deceased bowlers, so lists stay predictable. `AddressFactory` (`tests/Neba.TestFactory/Contact/AddressFactory.cs`) and `EmailAddressFactory` need no change.

New `tests/Neba.TestFactory/Legacy/LegacyBowlerRowFactory.cs` (internal, like `DiscordAlertFactory`; `Neba.TestFactory` exposes internals to `Neba.Api.Tests`). Blank values use `""`, as the Software stores them.

```csharp
using Neba.Api.Contacts.Domain;
using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

internal static class LegacyBowlerRowFactory
{
    public const int ValidId = 100_001;
    public const string ValidFirstName = "David";
    public const string ValidLastName = "Smith";
    public const int ValidGender = 0; // Male in the Software
    public const string ValidStreet = "123 Main St";
    public const string ValidCity = "Hartford";
    public const string ValidState = "CT";
    public const string ValidZip = "06103";
    public const string ValidCanadianState = "ON";
    public const string ValidCanadianPostalCode = "K1A 0B1";
    public const string ValidEmail = "test@domain.com";
    public const bool ValidDeceased = false;

    /// <summary>The Software's ZIP for a bowler outside the US; the real address is in the street line.</summary>
    public const string StandInZip = "99999";

    public static LegacyBowlerRow Create(
        int? id = null,
        string? firstName = null,
        string? middleInitial = null,
        string? lastName = null,
        string? suffix = null,
        int? gender = null,
        DateTime? dateOfBirth = null,
        string? usbcId = null,
        string? street = null,
        string? city = null,
        string? state = null,
        string? zip = null,
        string? email = null,
        bool? deceased = null)
        => new(
            Id: id ?? ValidId,
            FirstName: firstName ?? ValidFirstName,
            MiddleInitial: middleInitial,
            LastName: lastName ?? ValidLastName,
            Suffix: suffix,
            Gender: gender ?? ValidGender,
            DateOfBirth: dateOfBirth,
            UsbcId: usbcId,
            Street: street ?? ValidStreet,
            City: city ?? ValidCity,
            State: state ?? ValidState,
            Zip: zip ?? ValidZip,
            Email: email ?? ValidEmail,
            Deceased: deceased ?? ValidDeceased);

    /// <summary>A row with no address or email, as the Software stores it: empty strings in NOT NULL columns.</summary>
    public static LegacyBowlerRow CreateBlankContact(int? id = null, bool? deceased = null)
        => Create(id: id, street: string.Empty, city: string.Empty, state: string.Empty, zip: string.Empty, email: string.Empty, deceased: deceased);

    internal static IReadOnlyCollection<LegacyBowlerRow> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        var referenceDate = new DateTime(2008, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        return [.. Enumerable.Range(0, count).Select(index => Create(
            id: ValidId + index,
            firstName: faker.Name.FirstName(),
            lastName: faker.Name.LastName(),
            gender: faker.Random.Int(0, 1),
            dateOfBirth: faker.Date.Past(60, referenceDate).Date,
            street: faker.Address.StreetAddress(),
            city: faker.Address.City(),
            state: faker.PickRandom(UsState.List.ToArray()).Value,
            zip: faker.Address.ZipCode("#####"),
            email: faker.Internet.Email()))];
    }

    public static IReadOnlyCollection<LegacyBowlerRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
```

#### The Software's table in tests

Legacy job tests run against a real **SQL Server** in Testcontainers (`tests/Neba.TestFactory/Infrastructure/LegacySqlServerFixture.cs`, collection `LegacyDatabasesTestScope`). Each class creates its own `Bowlers` table in `CreateSchemaAsync`. Six classes must gain the columns (the weekly one keeps `Audit_UpdatedTimestamp`):

- `tests/Neba.Api.Tests/Legacy/Bowlers/NewBowlerTests.cs`
- `tests/Neba.Api.Tests/Legacy/Bowlers/UpdateBowlerTests.cs`
- `tests/Neba.Api.Tests/Legacy/Sync/WeeklyLegacySyncTests.cs`
- `tests/Neba.Api.Tests/Legacy/BowlerMemberships/BowlerMembershipTests.cs`
- `tests/Neba.Api.Tests/Legacy/Sync/BowlerMembershipWeeklySyncTests.cs`
- `tests/Neba.Api.Tests/Auditing/BowlerNameChangeAuditIntegrationTests.cs` (also constructs `UpdateBowlerSyncJob`, so it passes the new notifier)

`GenerateSeasonStatsJobTests` reads the separate Stats row and does not change.

```sql
    MailingAddress_Street nvarchar(50) NOT NULL DEFAULT '',
    MailingAddress_City nvarchar(50) NOT NULL DEFAULT '',
    MailingAddress_State nvarchar(2) NOT NULL DEFAULT '',
    MailingAddress_Zip nvarchar(9) NOT NULL DEFAULT '',
    Email nvarchar(50) NOT NULL DEFAULT '',
    Deceased bit NOT NULL DEFAULT 0
```

The defaults keep every existing `INSERT INTO Bowlers (...)` working and make existing rows read as blank contact, so strict notifier mocks with no setups still pass. Each `InsertLegacyBowlerAsync` gains optional `street`, `city`, `state`, `zip`, `email` and `deceased` (blank or false by default); each `SeedExistingBowlerAsync` gains `address`, `emailAddress`, `legacyAddressText` and `isDeceased`. Optionally move the DDL and insert into one helper, `tests/Neba.TestFactory/Infrastructure/LegacyBowlersTable.cs`, taking a `LegacyBowlerRow`, so the six copies cannot drift.

#### Test list

Format: DisplayName | trait | Component. Follow the repo rules: `[UnitTest]`/`[IntegrationTest]`, `[Component]`, `DisplayName`, AAA comments, `MockBehavior.Strict`, `NullLogger<T>.Instance` (or `FakeLogger<T>` to assert log text), Shouldly, `#nullable disable` for null inputs.

**`tests/Neba.Api.Tests/Features/Bowlers/Domain/BowlerDeceasedTests.cs` (new)**

- MarkDeceased should set IsDeceased | Unit | Bowlers
- MarkDeceased should clear the email | Unit | Bowlers
- MarkDeceased should keep only the region and country of a US address and clear the coordinates | Unit | Bowlers
- MarkDeceased should keep only the province and Canada for a Canadian address | Unit | Bowlers
- MarkDeceased should leave a missing address null | Unit | Bowlers
- MarkDeceased should clear LegacyAddressText | Unit | Bowlers
- MarkDeceased should keep the date of birth | Unit | Bowlers
- MarkDeceased should change nothing when the bowler is already deceased | Unit | Bowlers

**`tests/Neba.Api.Tests/Contacts/Domain/AddressTests.cs` (extend)**

- ToRegionOnly should keep region and country and empty the street, city and postal code (Theory: US, Canadian) | Unit | Contact.Address
- ToRegionOnly should drop the unit and coordinates | Unit | Contact.Address
- CreateRegionOnly should build a US address with only the state | Unit | Contact.Address
- CreateRegionOnly should build a Canadian address with only the province | Unit | Contact.Address
- CreateRegionOnly should throw when the state is null; same for the province (`#nullable disable`) | Unit | Contact.Address

**`tests/Neba.Api.Tests/Features/Series/Domain/SeriesAdvancementErrorsTests.cs` (extend)**

- BowlerNotSelectable should be a Validation error with the message "This bowler cannot be chosen." | Unit | Series

**`tests/Neba.Api.Tests/Legacy/Bowlers/LegacyContactMappingTests.cs` (new; all Unit | Legacy)**

- Normalize should ignore case and extra spacing (Theory)
- Normalize should ignore postal punctuation (Theory: `06103-1234`/`061031234`, `K1A 0B1`/`k1a0b1`)
- Normalize should give the same text for a website street and unit as for the Software's one-line street
- Normalize should give different text when the street differs
- Normalize should give the same text for a row and the address ReadAddress builds from it
- ReadAddress should read a US row as a United States address with no unit or coordinates
- ReadAddress should read a Canadian row as a Canadian address with the postal code normalized
- ReadAddress should trim padded fields and read the state code regardless of case and padding
- ReadAddress should report a stand-in for the ZIP 99999, 999999999 and 99999-9999 (Theory) and build no address
- ReadAddress should report a stand-in even when the state cannot be read
- ReadAddress should report unreadable for a state that is not a US state or Canadian province (Theory: `XX`, `UK`, blank state with the rest present)
- ReadAddress should report unreadable for a postal code that does not fit the country (Theory: US `1234`, US `K1A 0B1`, Canadian `06103`)
- ReadAddress should report blank when street, city and ZIP are empty, whitespace or null, with or without a state (Theory; null via `with`)
- ReadAddress should report unreadable for a partly blank row (Theory: street, city or ZIP blank alone)
- ReadAddress should return the normalized text for readable, stand-in and unreadable rows, and none for blank
- ReadRegionOnly should build a region-only US or Canadian address from the state (Theory)
- ReadRegionOnly should return null for a stand-in row or an unknown state
- ReadEmail should return a valid email trimmed, keeping its case
- ReadEmail should report blank for empty, whitespace or null (Theory)
- ReadEmail should report invalid for text that is not an email (Theory)

**`tests/Neba.Api.Tests/Legacy/Bowlers/LegacyBowlerMappingTests.cs` (extend; all Unit | Legacy)**

`CreateBowler`:

- CreateBowler should set the address, email and saved Software text from a readable row, with no coordinates
- CreateBowler should leave address and email null and report no problem for a blank row
- CreateBowler should report AddressUnreadable and still build the bowler without an address
- CreateBowler should report EmailInvalid and still build the bowler without an email
- CreateBowler should report StandInWithoutAddress for a stand-in row and save its text but no address
- CreateBowler should mark a deceased row: no email, region-only address, no saved text
- CreateBowler should give a deceased row with only a state a region-only address and report no problem (Theory: US, Canadian)
- CreateBowler should keep the date of birth on a deceased row
- CreateBowler should extract a quoted nickname
- CreateBowler should log each contact problem with the legacy bowler id and no address or email (FakeLogger)

`ApplyContact`:

- ApplyContact should keep the website address and saved text when the Software address is blank
- ApplyContact should keep the website email when the Software email is blank
- ApplyContact should replace a different address, clear the coordinates and update the saved text
- ApplyContact should change nothing for the same address written differently (Theory: case, spacing, ZIP dash, street and unit split)
- ApplyContact should save the text but keep the address and coordinates when the address matches and no text was saved
- ApplyContact should change nothing for a stand-in whose text matches the saved text
- ApplyContact should keep the website address, replace the saved text and report StandInChanged when the stand-in text changed
- ApplyContact should report StandInChanged when a stand-in row meets a website address with no saved text
- ApplyContact should report StandInWithoutAddress and leave the address null for a stand-in when the website has none
- ApplyContact should keep the website address and saved text and report AddressUnreadable
- ApplyContact should keep the website email and report EmailInvalid
- ApplyContact should change nothing when the email differs only in case
- ApplyContact should replace a different email with the trimmed Software text
- ApplyContact should set the email when the website has none
- ApplyContact should mark a bowler from a deceased row once and report Changed only the first time
- ApplyContact should never clear the mark when the row is not marked
- ApplyContact should not give a deceased bowler an address or email from an unmarked row
- ApplyContact should give a deceased bowler with no address a region-only address once (a second call changes nothing)

**`tests/Neba.Api.Tests/Legacy/Bowlers/UpdateBowlerTests.cs` (extend)**

Unit, in `BowlerApplyLegacyUpdateTests` (Unit | Legacy). Rewrite the existing tests for the new `ApplyLegacyUpdate(row, logger)` signature, then add:

- ApplyLegacyUpdate should keep the website nickname when the first name has no quoted nickname
- ApplyLegacyUpdate should keep a deceased bowler's date of birth when none is provided
- ApplyLegacyUpdate should keep the date of birth when the row brings the mark and no birth date
- ApplyLegacyUpdate should replace a deceased bowler's date of birth when one is provided
- ApplyLegacyUpdate should still clear a living bowler's date of birth when none is provided (existing behavior)
- ApplyLegacyUpdate should return Changed false when nothing differs
- ApplyLegacyUpdate should apply nothing and return the error when the name is invalid

Integration, in `UpdateBowlerSyncJobTests` (Integration | Legacy). `CreateJob` gains `Mock<IManualInterventionNotifier>? notifier`, strict with no setups by default:

- SyncAsync should keep the website nickname when the legacy first name has no quoted nickname
- SyncAsync should replace the website nickname when the legacy first name has a quoted nickname
- SyncAsync should save the address, email and saved text from the legacy row
- SyncAsync should keep the website address and email and send no alert when the legacy values are blank
- SyncAsync should replace a changed address, clear its coordinates and evict the bowlers cache tag
- SyncAsync should keep the address and coordinates when the legacy address is the same written differently
- SyncAsync should keep the website address and alert with the legacy bowler id when a stand-in address changed
- SyncAsync should alert when a stand-in row has no website address
- SyncAsync should save the name, gender and birth date and alert when the address cannot be read
- SyncAsync should save the rest and alert when the email is invalid
- SyncAsync should send the alert before saving (a throwing notifier leaves the bowler unchanged)
- SyncAsync should mark a bowler deceased: clear the email, keep only the region and drop the coordinates
- SyncAsync should keep the birth date when a deceased row has none
- SyncAsync should keep a bowler deceased when the legacy row is not marked
- SyncAsync should give a deceased bowler with no website address a region-only address from the legacy state
- SyncAsync should apply the address, email and mark when it falls back to create
- SyncAsync should alert on a contact problem when it falls back to create
- SyncAsync should name only legacy bowler ids and reasons in the alert and log, never the address or email

Alert assertions follow the existing pattern (`WeeklyLegacySyncTests`): a strict mock with `.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>())).Callback(...)` captures the alert. The "never the address or email" tests also check that `Title`, `Body` and every `Metadata` value, and each `FakeLogger` record's `Message`, contain none of the test's street, city, ZIP or email text.

**`tests/Neba.Api.Tests/Legacy/Bowlers/NewBowlerTests.cs` (extend `NewBowlerSyncJobTests`; Integration | Legacy).** `CreateJob` gains a strict notifier.

- SyncAsync should save the address, email and saved text from the legacy row
- SyncAsync should extract a quoted nickname from the legacy first name
- SyncAsync should create a deceased row as deceased with a region-only address, no email and its birth date
- SyncAsync should create the bowler and alert with the legacy bowler id when the address cannot be read
- SyncAsync should create the bowler and alert when the email is invalid
- SyncAsync should create the bowler without an address, save the stand-in text and alert
- SyncAsync should leave an already synced bowler's address untouched and send no alert (extend the existing no-op test)
- SyncAsync should name only legacy bowler ids and reasons in the alert and log

**`tests/Neba.Api.Tests/Legacy/Sync/WeeklyLegacySyncTests.cs` (extend `BowlerWeeklySyncJobTests`; Integration | Legacy)**

- SyncAsync should read a deceased row updated before the since value and mark the bowler
- SyncAsync should create a deceased bowler from a deceased row outside the window
- SyncAsync should report a re-read deceased row as already current, write nothing and evict nothing
- SyncAsync should keep a deceased bowler's birth date and report it current when the row has none
- SyncAsync should keep a bowler deceased when the row in the window is not marked
- SyncAsync should count a changed address as updated and clear its coordinates
- SyncAsync should report the same address written differently as already current
- SyncAsync should update once when only the saved text is new, then report already current
- SyncAsync should keep the website address and email and report already current when the legacy values are blank
- SyncAsync should keep the website nickname when the row has no quoted nickname (existing behavior through the new path)
- SyncAsync should send one alert that groups contact problems by reason, with legacy bowler ids
- SyncAsync should send one alert holding both failed rows and contact problems
- SyncAsync should use the contact title when only contact problems occurred
- SyncAsync should drop a failed row's contact problems from the alert
- SyncAsync should name only legacy bowler ids and reasons in the alert

**`tests/Neba.Api.Tests/Legacy/BowlerMemberships/BowlerMembershipTests.cs` and `tests/Neba.Api.Tests/Legacy/Sync/BowlerMembershipWeeklySyncTests.cs` (extend; Integration | Legacy)**

- SyncAsync should create a missing bowler with the Software address, email and deceased mark
- SyncAsync should log, not alert, a contact problem when it creates a missing bowler (the weekly one asserts its captured `alerts` list is empty)

**Query tests** (Integration, on `AppDbContextFixture`, no mocks)

- `tests/Neba.Api.Tests/Features/Bowlers/SearchBowlers/SearchBowlersQueryHandlerTests.cs` (Bowlers): leaves out a deceased bowler whose name matches; still returns 20 living bowlers when deceased bowlers sort first.
- `tests/Neba.Api.Tests/Features/Tournaments/ListEligibleBowlers/ListEligibleBowlersQueryHandlerTests.cs` (Tournaments): leaves out a deceased bowler who meets the threshold. Its `.verified.txt` uses `Create`, so it does not change.
- `tests/Neba.Api.Tests/Features/Series/ListStageResults/ListStageResultsQueryHandlerTests.cs` (Series): leaves out deceased bowlers' rows.
- `tests/Neba.Api.Tests/Features/Series/StageResultRowsReaderTests.cs` (Series): `ReadAsync` leaves out deceased bowlers from website results; from the historical fallback; returns an empty list, not historical rows, when every placed website bowler is deceased. `ReadForTournamentsAsync` and `ReadHistoricalAsync` keep deceased bowlers.

**Handler tests** (Integration through `AdvancementWriteContext`; every existing constructor call in both files gains `fixture.CreateDbContext()`, as does `tests/Neba.Api.Tests/Features/Series/Series2025ReplayTests.cs`)

- `CreateStageOverrideCommandHandlerTests` (Series): returns BowlerNotSelectable, takes no lock, reads no facts and saves nothing when an Add names a deceased bowler (pass `KeyedLockDoubles.Granting`, verify `TryAcquireAsync` `Times.Never`, `FactsReaderDoubles.VerifyReadTimes(reader, Times.Never)`, `run.Saves.Saves == 0`); saves a Clear override for a deceased bowler who holds a slot.
- `ReplaceFinalistCommandHandlerTests` (Series): returns BowlerNotSelectable and changes nothing when the incoming bowler is deceased; still lets a deceased outgoing finalist be replaced.
- Endpoint tests: no new tests and no snapshot changes; both endpoints already declare 422 and the generic error-mapping theories cover it.

**Database**

- `tests/Neba.Api.Tests/Database/Configurations/BowlerConfigurationTests.cs` (Unit | Bowlers): Address maps to the eight columns as an optional complex property; `email_address` nullable; `is_deceased` boolean, not nullable, default false; `legacy_address_text` varchar(150), nullable.
- New `tests/Neba.Api.Tests/Database/Configurations/BowlerContactPersistenceTests.cs` (Integration | Bowlers): a bowler with address, email and saved text reads back the same; a region-only address reads back with empty street, city and postal code; a bowler with no address or email reads back null for both; a deceased bowler reads back `IsDeceased` (EF fills the private setter).
- `tests/Neba.Api.Tests/Auditing/AuditClassificationInventoryTests.Inventory_ShouldMatchApprovedClassifications.verified.txt` gains 11 Bowler rows to approve: Personal for `city`, `country`, `email_address`, `latitude`, `legacy_address_text`, `longitude`, `postal_code`, `region`, `street`, `unit`; Private for `is_deceased`.

**`tests/Neba.Api.Tests/Architecture/BowlerContactExposureTests.cs` (new).** Copies the walker from `HashExposureTests`. A type is "bowler-shaped" when its name contains `Bowler` or it has a `BowlerId` property, which keeps sponsor, center and user addresses and emails out of scope. A scan of today's contracts found no offender.

```csharp
using System.Reflection;
using System.Text.RegularExpressions;

using FastEndpoints;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts;
using Neba.Api.Database;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Architecture;

/// <summary>
/// A bowler's address, email and deceased mark never leave the API.
/// </summary>
[UnitTest]
[Component("Architecture")]
public sealed partial class BowlerContactExposureTests
{
    [GeneratedRegex("deceased", RegexOptions.IgnoreCase)]
    private static partial Regex DeceasedName();

    [GeneratedRegex("address|email|street|city|postal|zip", RegexOptions.IgnoreCase)]
    private static partial Regex ContactName();

    // One bowler's data: the type's name says Bowler, or it carries a BowlerId.
    private static bool IsBowlerShaped(Type type)
        => type.Name.Contains("Bowler", StringComparison.OrdinalIgnoreCase)
            || type.GetProperties(BindingFlags.Instance | BindingFlags.Public).Any(property => property.Name == "BowlerId");

    // The given types and everything reachable from their public properties.
    private static List<string> FindOffenders(IEnumerable<Type> roots)
    {
        var offenders = new List<string>();
        var seen = new HashSet<Type>();
        var queue = new Queue<Type>(roots);

        while (queue.TryDequeue(out var type))
        {
            if (!seen.Add(type))
            {
                continue;
            }

            foreach (var argument in type.IsGenericType ? type.GetGenericArguments() : [])
            {
                queue.Enqueue(argument);
            }

            if (type.IsArray)
            {
                queue.Enqueue(type.GetElementType()!);
            }

            if (type.Namespace?.StartsWith("Neba.", StringComparison.Ordinal) != true)
            {
                continue;
            }

            var bowlerShaped = IsBowlerShaped(type);

            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public))
            {
                var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                var isContactType = propertyType == typeof(Address) || propertyType == typeof(EmailAddress);

                if (DeceasedName().IsMatch(property.Name)
                    || (bowlerShaped && (isContactType || ContactName().IsMatch(property.Name))))
                {
                    offenders.Add($"{type.FullName}.{property.Name}");
                }

                queue.Enqueue(propertyType);
            }
        }

        return offenders;
    }

    private static IEnumerable<Type> EndpointResponseTypes()
    {
        foreach (var type in typeof(AppDbContext).Assembly.GetTypes().Where(t => !t.IsAbstract))
        {
            for (var parent = type.BaseType; parent is not null; parent = parent.BaseType)
            {
                if (!parent.IsGenericType)
                {
                    continue;
                }

                var definition = parent.GetGenericTypeDefinition();
                if (definition == typeof(Endpoint<,>))
                {
                    yield return parent.GetGenericArguments()[1];
                }
                else if (definition == typeof(EndpointWithoutRequest<>))
                {
                    yield return parent.GetGenericArguments()[0];
                }
            }
        }
    }

    [Fact(DisplayName = "No contract type should carry a deceased mark, or a bowler's address or email")]
    public void Contracts_ShouldNotExposeBowlerContactOrDeceasedMark()
    {
        // Arrange
        var types = typeof(CollectionResponse<>).Assembly.GetTypes();

        // Act
        var offenders = FindOffenders(types);

        // Assert
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "No endpoint response should carry a deceased mark, or a bowler's address or email")]
    public void EndpointResponses_ShouldNotExposeBowlerContactOrDeceasedMark()
    {
        // Arrange
        var types = EndpointResponseTypes().ToList();

        // Act
        var offenders = FindOffenders(types);

        // Assert
        types.ShouldNotBeEmpty();
        offenders.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The check should catch a deceased mark anywhere and bowler contact data by type or name, but not another type's address")]
    public void FindOffenders_ShouldReportOffenders()
    {
        // Arrange
        Type[] types = [typeof(Outer)];

        // Act
        var offenders = FindOffenders(types);

        // Assert
        offenders.Count.ShouldBe(4);
        offenders.ShouldContain(o => o.EndsWith("+Outer.IsDeceased", StringComparison.Ordinal));
        offenders.ShouldContain(o => o.EndsWith("+FinalistRow.Email", StringComparison.Ordinal));
        offenders.ShouldContain(o => o.EndsWith("+FakeBowlerSummary.Home", StringComparison.Ordinal));
        offenders.ShouldContain(o => o.EndsWith("+FakeBowlerSummary.City", StringComparison.Ordinal));
    }

    // Properties here are public so the check, which reads public properties, can see them.
    internal sealed class Outer
    {
        public IReadOnlyCollection<FinalistRow> Rows { get; init; } = [];

        public FakeBowlerSummary? Bowler { get; init; }

        public CenterSummary? Center { get; init; }

        public bool IsDeceased { get; init; }
    }

    internal sealed class FinalistRow
    {
        public string BowlerId { get; init; } = string.Empty;

        public string? Email { get; init; }
    }

    internal sealed class FakeBowlerSummary
    {
        public string Name { get; init; } = string.Empty;

        public Address? Home { get; init; }

        public string? City { get; init; }
    }

    // Not bowler-shaped: a center's street and email are allowed.
    internal sealed class CenterSummary
    {
        public string Street { get; init; } = string.Empty;

        public string? EmailAddress { get; init; }
    }
}
```

**`tests/Neba.Api.Tests/Compliance/BowlerColumnClassificationTests.cs` (new).** Reads the real `AppDbContext` model the way the inventory test does.

```csharp
using Microsoft.EntityFrameworkCore;

using Neba.Api.Compliance;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Compliance;

[UnitTest]
[Component("Auditing")]
public sealed class BowlerColumnClassificationTests
{
    private static IReadOnlyDictionary<string, AuditSensitivity> BowlerColumns()
    {
        // The connection is never opened; only the model is read.
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=unused")
            .UseSnakeCaseNamingConvention()
            .Options);

        return AuditColumnClassification.For(context.Model.FindEntityType(typeof(Bowler))!);
    }

    [Theory(DisplayName = "Each bowler address, email and saved Software text column should be Personal")]
    [InlineData("street")]
    [InlineData("unit")]
    [InlineData("city")]
    [InlineData("region")]
    [InlineData("country")]
    [InlineData("postal_code")]
    [InlineData("latitude")]
    [InlineData("longitude")]
    [InlineData("email_address")]
    [InlineData("legacy_address_text")]
    public void For_ShouldClassifyBowlerContactColumn_AsPersonal(string column)
    {
        // Arrange

        // Act
        var columns = BowlerColumns();

        // Assert
        columns.ShouldContainKey(column);
        columns[column].ShouldBe(AuditSensitivity.Personal);
    }

    [Fact(DisplayName = "The bowler is_deceased column should be Private")]
    public void For_ShouldClassifyIsDeceased_AsPrivate()
    {
        // Arrange

        // Act
        var columns = BowlerColumns();

        // Assert
        columns.ShouldContainKey("is_deceased");
        columns["is_deceased"].ShouldBe(AuditSensitivity.Private);
    }
}
```

Copy the `AppDbContext` construction from `AuditClassificationInventoryTests` if it differs from the block above.

### Docs

- `docs/learnings/backend.md`: a "Deceased bowlers" section with the table from "Where deceased bowlers come back" and the rule that every new bowler search or picker decides whether deceased bowlers come back (and never through an option on a public endpoint).
- `CLAUDE.md`, under "Backend": one line, "Every bowler search or picker decides whether deceased bowlers come back; filter by name, never a global query filter (`docs/learnings/backend.md`)."
- `docs/ubiquitous-language.md`, Bowler identity table: `Address`, `EmailAddress`, `IsDeceased`; and a **Deceased** entry (set once from the Software, never cleared; keeps region, country and birth date; left out of searches and pickers).

### Hand-over prompts

Two outputs of this plan are prompts for other work. Neither runs in the implementation session.

#### LINQPad import prompt

Paste into a fresh session in this repository after Phase 1 is merged and deployed:

```text
Write a LINQPad script, data-migration/v1.5.0- Bowler Contact Port.linq, that brings every bowler's mailing address,
email and deceased mark from the management software (the Software, SQL Server) to the website (Postgres) once.

Follow the pattern of data-migration/v1.2.0- USBC Id Migration.linq: the same <Query Kind="Program"> header and
LINQPad.Drivers.EFCore.DynamicDriver connection to the website database, Microsoft.Data.SqlClient for the Software through
QuerySoftwareDatabaseAsync(Util.GetPassword("nebamgmtv3.connectionstring")), website bowlers matched by LegacyId in a
tracked dictionary, `const bool Commit = false;` for a dry run, a reconciling Summary dump, and one SaveChangesAsync.
Read docs/plans/bowler-addresses-emails-deceased.md, sections "Decisions locked in during scoping" and Phase 1's
LegacyContactMapping and LegacyBowlerMapping.ApplyContact, and copy their rules exactly. The script cannot reference
Neba.Api, so restate the rules in the script.

Software columns (dbo.Bowlers): Id, MailingAddress_Street, MailingAddress_City, MailingAddress_State, MailingAddress_Zip,
MailingAddress_Latitude, MailingAddress_Longitude, MailingAddress_Verified, Email, Deceased. All are NOT NULL except the
coordinates; blank means ''. Website columns (app.bowlers): street, unit, city, region, country, postal_code, latitude,
longitude, email_address, is_deceased, legacy_address_text. Check how the dynamic driver names them before writing.

Rules:
1. Country from the state: a US state code (the 50 states and DC) gives US, a Canadian province or territory code gives CA,
   anything else is unreadable. Validate the ZIP (5 or 9 digits) or Canadian postal code (A1A 1A1) the way
   Neba.Api.Contacts.Domain.Address.Create does; store the ZIP as digits only and the postal code upper case with no
   space. Street holds street and unit together: put it all in street, unit null.
2. Blank (street, city and ZIP all blank) leaves the website value alone. A blank email leaves it alone. An invalid email
   or unreadable address is reported and the rest of the bowler still saves.
3. Stand-ins: ZIP 99999 or 999999999. Build the real address by parsing the street line (for example
   "123 Main St, Toronto, ON M5V 2T6"). List every stand-in with the Software text and the parsed result for review by
   hand. Keep a `ManualAddresses` dictionary keyed by legacy id that overrides any parsed or unreadable address; the
   product owner fills it before committing. A stand-in that is neither parsed nor in ManualAddresses gets no address
   and is reported.
4. Coordinates (first import only): take them when latitude and longitude are both present, in range and not 0,0.
   Count the rows taken where MailingAddress_Verified = 0, and dump them, so the rule can be changed before committing.
5. legacy_address_text: the normalized one-line text of the Software row, "STREET, CITY, ST POSTAL" (upper case, single
   spaces, postal letters and digits only), for every readable or stand-in row. Use exactly the normalization in the
   plan's LegacyContactMapping.Normalize, or the first sync will see every address as changed.
6. The website may already hold an address written by the sync since the deploy. If its normalized text equals the
   Software's, keep it and only add coordinates if it has none. If it differs, the Software's replaces it.
7. Deceased: set is_deceased = true; clear email_address and legacy_address_text; keep only region and country of the
   address (street, city and postal code '' and unit, latitude, longitude null). A deceased bowler with no address gets
   a region-only address from the Software state, unless the row is a stand-in. Never touch date_of_birth. List every
   deceased bowler whose Software state is CT with a blank street, for review (an erased stand-in looks like this).
8. Never set is_deceased = false.

Dumps: Summary (counts that reconcile to the Software row count), legacy bowlers with no website match, unreadable
addresses, invalid emails, stand-ins with their parse, coordinates taken where Verified = 0, deceased CT rows, and a
sample of 25 updates. The dumps may show addresses: the script runs on the product owner's machine and is not committed
with output.

After a commit run: clear the cache once (account menu, Clear Cache), so the Invitational eligible list drops deceased
bowlers at once rather than within its one-day expiry.
```

#### Software change prompt (nebamgmt-v3)

Paste into a session in `~/Projects/bowlneba/nebamgmt-v3`:

```text
Make marking a bowler deceased reach the NEBA website, and stop later saves from undoing the mark.

1. Data/NEBA.Data/Repositories/Membership/BowlerRepository.cs, Deceased(int bowlerId): call
   PopulateUpdateAudit(bowler.Audit) before Commit(), so Audit_UpdatedTimestamp changes and the website's weekly sync
   sees the row.
2. Membership/NEBA.Membership.BusinessLogic/Bowlers/DeceasedBowlerBO.cs, Execute: after DataAccess.Deceased(bowlerId)
   succeeds, call NEBA.Common.Adapters.WebsiteSyncAdapter.NotifyBowlerUpdated(bowlerId), the same call
   UpdateBowlerBO.Update makes after DataAccess.Update.
3. BowlerRepository's IUpdate<Bowler>.Update: BowlerEntityMapper.Map(bom) never copies Deceased (the BOM has no such
   field), so attaching the mapped entity as Modified writes Deceased = 0, and the read mapper hides a deceased bowler's
   DateOfBirth, so the save writes null. Before attaching, read the stored Deceased and DateOfBirth for bowler.Id with
   AsNoTracking; set entity.Deceased to the stored value, and when it is true and entity.DateOfBirth is null, keep the
   stored DateOfBirth.
4. Tests in Tests/: the Deceased repository method stamps the audit; DeceasedBO calls the adapter only on success (follow
   how existing BO tests handle WebsiteSyncAdapter); Update keeps Deceased and the stored birth date for a deceased bowler.

The website reads only. No change to the Software's database schema or to the website's write login grants.
```

### Deploy order

1. Deploy the website. The migration adds the columns; syncs start filling them for bowlers they touch.
2. Run the LINQPad import as a dry run; review the report and the stand-ins; fill `ManualAddresses`.
3. Commit the import, then clear the cache once (account menu, Clear Cache).
4. Ship the Software change. Until then the weekly sync picks up new deceased marks.

### Deferred

- Marking a bowler deceased on the website, and what it clears beyond this plan.
- A website search for adding a Hall of Famer.
- `Scripts/Merge Bowler.sql` in the Software, which neither the timestamp nor the adapter sees (#131).

### Notes: plan versus code, and not checked

- Commit 3: `HallOfFameInductionConfigurationTests` builds its own model and registers `Bowler` by hand, so it now also ignores `Bowler.Address` and `Bowler.EmailAddress`; without that EF reads `Address` as an entity and fails on `Country`. The migration generated as predicted with no version warning (`ProductVersion` 10.0.15), and the `BowlerContactPersistenceTests` assumption held (region-only address round-trips).
- Commit 4: Dapper matched `LegacyBowlerRow`'s constructor with the aliased columns, and no analyzer rejected the interpolated SQL (the `DAP005` pragmas stay where they were). The test classes are not all named after their files, so run the legacy tests with `--filter-namespace "Neba.Api.Tests.Legacy*"`. The test insert helpers gain their contact parameters in commits 6 and 7, when a test first needs them.
- Commit 5: `LegacyContactMapping.cs` compiled as drafted, and `FeatureBoundaryTests` raised no objection to `Legacy` using `Contacts.Domain`.
- Commit 6: the code compiled as drafted. `UpdateBowlerSyncJob` gets its `NotifyContactProblemsAsync` helper here (commit 7 reuses it for the update path). The test insert helpers in the five legacy test classes now take `street`, `city`, `state`, `zip`, `email` and `deceased` (blank or false by default).
- Commit 7: in `BowlerWeeklySyncJob.SyncAsync` the draft's `_ = outcome switch { ... }` does not compile (`_` is the `using var _` actor scope), so the outcome counts use a plain `switch`. Everything else compiled as drafted.
- The functional draft said the test copy of the Software's table runs on Postgres. It is SQL Server.
- The functional draft listed `AppDbContext` injection for `ReplaceFinalist` only; `CreateStageOverride` needs it too.
- `ListStageResults` also reads historical results; the code filters that branch with its own query.
- Not checked: Dapper's constructor match with the aliased columns (the order is assumed to matter, so `SelectColumns` follows the constructor); whether an analyzer flags the interpolated SQL; EF round-tripping a region-only optional address (covered by `BowlerContactPersistenceTests`); whether `FeatureBoundaryTests` objects to `Legacy` using `Contacts.Domain` (other features already do); the Software's production schema (taken from its EDMX); whether the `dotnet ef` 11 tool generates cleanly against EF 10.0.15 packages. No build or test ran during planning.

## Phase 2: UI

**No UI work.** The product owner asked for a backend-only change, and nothing in `src/Neba.Website.Server` changes: no page, component, Refit method, view model, bUnit test, Playwright spec or e2e mock. The UI mockup and UI code stages were skipped for that reason.

### What users see without a UI change

| Screen | Change | Why no code is needed |
| --- | --- | --- |
| Check team eligibility, bowler picker (`BowlerPicker.razor`) | Deceased bowlers no longer appear in the search | `GET /bowlers` leaves them out |
| Series page, point list **Add** search (`SeriesDetail.PointsList.razor.cs`) | Same | Same endpoint |
| Tournament page, Invitational **Eligible bowlers** (`EligibleBowlers.razor`) | Deceased bowlers leave the list (at once after the post-import cache clear; otherwise within the one-day cache expiry or the next bowler sync) | `ListEligibleBowlers` leaves them out |
| Series page, stage override **Add** (`StageOverrideModal.razor`) | Deceased bowlers leave the choices | `ListStageResults` leaves them out |
| Series page, **Replace** a finalist (`FinaleReplaceModal.razor`) | Deceased bowlers leave the choices | Changed after commit 10; see "Replace-a-finalist choices" |

### Help docs

- `docs/help/series-payouts.md`, troubleshooting table: a row for "Couldn't replace the finalist: This bowler cannot be chosen." with the cause "This bowler can no longer be picked, for example because they have died. Pick another bowler."
- `docs/help/series-advancement.md`, "Add a bowler to the point list" and the stage override section: one sentence each, "Bowlers who have died are not listed."
- No change to public help (`check-team-eligibility.md`, `invitational-eligibility.md`): the public pages say nothing about deceased bowlers, and the mark is never public.

### Replace-a-finalist choices

Built on this branch after commit 10 (product owner, 2026-12-02), so no issue is needed. This replaces the "backend only" statements above for the replace-a-finalist list.

- Each position in `GET /series/{id}/advancement` (behind `CanViewSeriesAdvancement`) has `CanBeChosen`, false for a deceased bowler. The name gives no reason.
- `FinaleReplaceModal` lists and pre-selects only bowlers who can be chosen, and drops the "Swap the same two back" line when the outgoing finalist cannot be chosen.
- The server refusal stays, for a page loaded before the mark arrived.

## Commit plan

Work on branch `294-feature-bowler-addresses-emails-and-deceased-mark-from-the-management-software`; the PR targets `release/v1.5.0`. `Directory.Build.props` already says `<Version>1.5.0</Version>`, which a PR to `release/v1.5.0` requires, so no commit bumps it.

Each commit builds and passes its own tests (`dotnet build`, then the tests named, then `dotnet test --filter-trait "Category=Unit"` for the whole unit suite) before the next one starts. Stage files by name; never `git add -A`. End each message with the session's attribution lines.

1. **Add the bowler contact and deceased plan**
   - `docs/plans/bowler-addresses-emails-deceased.md`
   - Why: the plan is the record of every decision the code below follows.

2. **Add region-only addresses**
   - `src/Neba.Api/Contacts/Domain/Address.cs` (`ToRegionOnly`, `CreateRegionOnly` ×2)
   - `tests/Neba.Api.Tests/Contacts/Domain/AddressTests.cs`
   - Why: a deceased bowler keeps only a region; the value object owns that shape before anything uses it.

3. **Store bowler address, email and deceased mark**
   - `src/Neba.Api/Features/Bowlers/Domain/Bowler.cs` (four properties, `MarkDeceased`, remarks)
   - `src/Neba.Api/Database/Configurations/BowlerConfiguration.cs`
   - `src/Neba.Api/Database/Migrations/*_AddBowlerContactAndDeceased.cs`, its `.Designer.cs`, `AppDbContextModelSnapshot.cs` (generated; run the checks in "Migration `AddBowlerContactAndDeceased`")
   - `tests/Neba.TestFactory/Bowlers/BowlerFactory.cs`
   - `tests/Neba.Api.Tests/Features/Bowlers/Domain/BowlerDeceasedTests.cs` (new)
   - `tests/Neba.Api.Tests/Database/Configurations/BowlerConfigurationTests.cs`, `BowlerContactPersistenceTests.cs` (new)
   - `tests/Neba.Api.Tests/Compliance/BowlerColumnClassificationTests.cs` (new)
   - `tests/Neba.Api.Tests/Auditing/AuditClassificationInventoryTests.Inventory_ShouldMatchApprovedClassifications.verified.txt` (11 new rows, approved)
   - `tests/Neba.Api.Tests/Architecture/BowlerContactExposureTests.cs` (new)
   - Why: the properties, mapping and migration must land together, since EF cannot build the model with an unmapped `Address?` on `Bowler`; the classification and exposure tests guard the new personal data from the first commit that holds it.
   - Tests: `--filter-class` for each test class above, plus the integration persistence tests (Docker must be running).

4. **Read the Software's address, email and deceased columns**
   - `src/Neba.Api/Legacy/Bowlers/LegacyBowlerRow.cs` (new, with `SelectColumns`); remove the record from `NewBowler.cs`
   - The five readers switch to `SelectColumns`: `NewBowler.cs`, `UpdateBowler.cs`, `Sync/BowlerWeeklySyncJob.cs`, `BowlerMemberships/BowlerMembershipSyncJob.cs`, `Sync/BowlerMembershipWeeklySyncJob.cs` (weekly `WHERE` unchanged here)
   - The six SQL Server test schemas gain the columns: `NewBowlerTests.cs`, `UpdateBowlerTests.cs`, `WeeklyLegacySyncTests.cs`, `BowlerMembershipTests.cs`, `BowlerMembershipWeeklySyncTests.cs`, `Auditing/BowlerNameChangeAuditIntegrationTests.cs` (optionally through the new `tests/Neba.TestFactory/Infrastructure/LegacyBowlersTable.cs`)
   - `tests/Neba.TestFactory/Legacy/LegacyBowlerRowFactory.cs` (new)
   - Why: one column list for five Dapper queries, proven against the test copy of the Software's table before any rule reads the new fields. Behavior does not change yet.
   - Tests: the five legacy test classes and the audit integration test (all integration).

5. **Read and normalize Software addresses and emails**
   - `src/Neba.Api/Legacy/Bowlers/LegacyContactMapping.cs` (new)
   - `tests/Neba.Api.Tests/Legacy/Bowlers/LegacyContactMappingTests.cs` (new)
   - Why: the normalization, stand-in and country rules are pure functions; landing them alone keeps the large sync commits readable.

6. **Create bowlers with Software contact details**
   - `src/Neba.Api/Legacy/Bowlers/LegacyBowlerMapping.cs` (`LegacyContactProblem`, `LegacyContactResult`, `LegacyCreatedBowler`, `ApplyContact`, `CreateBowler` result, log message)
   - `src/Neba.Api/Legacy/Bowlers/LegacyContactAlerts.cs` (new)
   - `src/Neba.Api/Legacy/Bowlers/NewBowler.cs` (uses `CreateBowler`, notifier, alert before save)
   - Callers of the new `CreateBowler` result: `UpdateBowler.cs` (create fallback, notifier, alert before save), `Sync/BowlerWeeklySyncJob.cs` (create path uses `created.Value.Bowler`; its problems are only logged until commit 7), both membership jobs
   - `tests/Neba.Api.Tests/Legacy/Bowlers/LegacyBowlerMappingTests.cs`, `NewBowlerTests.cs`, `UpdateBowlerTests.cs` (create-fallback tests and the strict notifier in `CreateJob`), `BowlerMembershipTests.cs`, `BowlerMembershipWeeklySyncTests.cs`, `Auditing/BowlerNameChangeAuditIntegrationTests.cs` (new constructor)
   - Why: every way a bowler is created now takes address, email and mark through one function, and staff hear about what could not be read.

7. **Apply Software updates to address, email and deceased mark**
   - `src/Neba.Api/Legacy/Bowlers/UpdateBowler.cs` (`ApplyLegacyUpdate(row, logger)`: nickname kept, birth date kept for deceased, contact, mark; drop `LogLegacySuffixUnmappedForUpdate`)
   - `src/Neba.Api/Legacy/Sync/BowlerWeeklySyncJob.cs` (`OR Deceased = 1`, `Applied`, `Changed`-based unchanged check, `BuildAlert`; drop `LogLegacySuffixUnmappedForWeeklySync`)
   - `tests/Neba.Api.Tests/Legacy/Bowlers/UpdateBowlerTests.cs` (rewritten `BowlerApplyLegacyUpdateTests`, job tests), `tests/Neba.Api.Tests/Legacy/Sync/WeeklyLegacySyncTests.cs`
   - Why: updates follow #294's rules through one path, fix the nickname wipe, and pick up deceased marks the Software never timestamps.

8. **Leave deceased bowlers out of searches and pickers**
   - `src/Neba.Api/Features/Bowlers/SearchBowlers/SearchBowlersQueryHandler.cs`
   - `src/Neba.Api/Features/Tournaments/ListEligibleBowlers/ListEligibleBowlersQueryHandler.cs`
   - `src/Neba.Api/Features/Series/StageResultRowsReader.cs` (`ReadAsync` only)
   - `tests/Neba.Api.Tests/Features/Bowlers/SearchBowlers/SearchBowlersQueryHandlerTests.cs`, `Features/Tournaments/ListEligibleBowlers/ListEligibleBowlersQueryHandlerTests.cs`, `Features/Series/ListStageResults/ListStageResultsQueryHandlerTests.cs`, `Features/Series/StageResultRowsReaderTests.cs`
   - Why: a bowler who has died cannot be picked for a team, a point list, an Invitational or a stage.

9. **Refuse deceased bowlers as stage or finalist picks**
   - `src/Neba.Api/Features/Series/Domain/SeriesAdvancementErrors.cs`
   - `src/Neba.Api/Features/Series/CreateStageOverride/CreateStageOverrideCommandHandler.cs`, `src/Neba.Api/Features/Series/ReplaceFinalist/ReplaceFinalistCommandHandler.cs`
   - `tests/Neba.Api.Tests/Features/Series/Domain/SeriesAdvancementErrorsTests.cs`, `CreateStageOverride/CreateStageOverrideCommandHandlerTests.cs`, `ReplaceFinalist/ReplaceFinalistCommandHandlerTests.cs`, `Series2025ReplayTests.cs` (constructor)
   - `docs/help/series-payouts.md`, `docs/help/series-advancement.md` (the Phase 2 help lines)
   - Why: the replace-a-finalist list still shows deceased bowlers, so the server must refuse the pick; the help docs explain the message staff see.

10. **Document the deceased bowler rules**
    - `docs/learnings/backend.md` ("Deceased bowlers" section and table), `CLAUDE.md` (one line under Backend), `docs/ubiquitous-language.md` (Bowler fields and **Deceased** entry)
    - Why: every future bowler search must decide whether deceased bowlers come back, and the glossary must name the new fields.

After commit 10: run the full suite (`dotnet test --filter-trait "Category=Unit"` and `--filter-trait "Category=Integration"`; check each project's summary line, since a project with no matching tests exits 8), then see "Replace-a-finalist choices" in Phase 2. The LINQPad script and the Software change are not commits on this branch; they use the hand-over prompts after deploy.
