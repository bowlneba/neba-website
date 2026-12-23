# Registrations from the management software (#309)

Adds the `Registration` record to the website, loads the management software's past check-ins into it with a script, and keeps it current through three new `/legacy` endpoints. "The Software" below means the management software (`nebamgmt-v3`).

## Implementing this plan

The product owner approved every section on 2026-12-23. Do not plan it again.

### Read first

Do not read the whole file: it is about 1,900 lines, mostly code. Read, in order:

1. This section.
2. "Decisions locked in during scoping".
3. "How the sync works", at the start of Phase 1.
4. "Not checked", near the end of Phase 1.
5. "Commit plan".
6. For each commit, only the sections its row names in the map below.

There is no UI flow and there are no mockups. The only visible change is text on one panel (Phase 2).

### When two parts disagree

Decisions win, then "Not checked", then the code drafts, then issue #309 and older docs. Where a name here does not match the repository, the repository wins: use its name and correct the plan.

### State of the drafts

- Nothing has been compiled or run. Helper names, columns and file paths were checked against the code on 2026-12-23.
- The repository treats warnings as errors, so expect small analyzer fixes.
- The branch is `309-feature-registrations-and-lane-assignments-from-the-management-software`, from `release/v1.6.0`. The version is already 1.6.0.
- This plan and the skill change in commit 2 are not committed yet. They are in the working tree of that branch, so start there.

### For each commit

1. Read its entry in the commit plan and the sections in the map.
2. Make the changes in this session.
3. Run `dotnet build Neba.Website.slnx`, then only that commit's tests, for example `dotnet test --project tests/Neba.Api.Tests --filter-class "*RegistrationSyncJobTests"`. Integration tests need Docker. Show failures, not whole logs.
4. Fix failures. If the code ends up different from the plan, correct the plan.
5. Tick its box under Progress.
6. Stage files by name, with this plan. Commit with the subject given, a body that says why, and the attribution lines the session gives.

Run the full suite once, after commit 13. Run `npm run test:e2e` once too, because commit 9 changes the mock.

### Do not

- Do not use subagents to build it.
- Do not push, open a PR or tag unless asked.
- Do not divide the 1099 entry count by team size.
- Do not add a no-show status or anything about fines (#374, #321), money fields (#318, #319), "did not finish" (#309's Q5), a page, a public endpoint, a permission or a domain event.
- Do not call the record an Entry or a Check-in in website code. "Check-in" is for the Software's row.
- Do not work out spot letters.
- Do not delete an unpaid registration because its tournament completed.
- Do not edit `nebamgmt-v3` or write to its database. Its change is made from the prompt in this plan.
- Do not run the port script with `Commit = true`. The product owner runs it at release.

### Before specific commits

- **Commits 4 and 10:** use the `add-ef-migration` skill. Order columns by hand. Commit both migration files and the model snapshot.
- **Commits 4 and 10:** the audit inventory test compares against a stored file. Read the difference before accepting it. The only changes should be the registration lines in commit 4 and the two paid entry count lines in commit 10.
- **Commit 9:** search again for the old values before you start (the two searches under Tests).
- **Commit 11:** LINQPad is not part of the build. If you cannot run it, say so, and leave a dry run on a local database to the product owner.
- **Commit 12:** staff use the 1099 page once a year, so keep that help page detailed.

### Commit to section map

| Commit | Sections in Phase 1 |
| --- | --- |
| 1, 2 | None: the files are already written |
| 3 | Domain; Tests (factories, first two rows) |
| 4 | Database (all but the second migration); Tests (`RegistrationConfigurationTests`, `BowlerForeignKeyInventoryTests`, audit inventory) |
| 5 | How the sync works; Legacy sync (`LegacyRegistrationMapping.cs`, `RegistrationSyncJob.cs`); Tests; Decisions, "Deletes" |
| 6 | Legacy sync (`BowlerMembershipSyncJob.cs`); Tests |
| 7 | Legacy sync (the three route files, "Registration of the above"); Tests |
| 8 | Legacy sync (`RegistrationWeeklySyncJob.cs`, "Registration of the above"); Tests |
| 9 | Entry count for the 1099-NEC pay page, except its "Removed" list; Phase 2; Tests (pay count and e2e) |
| 10 | Entry count, "Removed" list; Database (second migration); Tests |
| 11 | Port script |
| 12 | Docs |
| 13 | None |

### Progress

- [x] 1. Plan registrations from the management software
- [x] 2. Make feature plans review the Software when it is involved
- [x] 3. Add the Registration domain model
- [x] 4. Store registrations
- [x] 5. Sync a check-in from the Software to a registration
- [x] 6. Link registrations to memberships as either one arrives or goes
- [x] 7. Accept registration calls from the Software
- [x] 8. Catch missed registration calls in the weekly sync
- [x] 9. Count 1099 pay entries from paid registrations
- [x] 10. Remove the Baker entry count copied from the Software
- [x] 11. Add the registration port script
- [x] 12. Document registrations and the new entry count
- [ ] 13. Run dotnet format

## Decisions locked in during scoping

All dated 2026-12-23 and made by the product owner unless marked as a default.

### Terms

- **Registration** is the record: one bowler in one squad. "Check in" stays as the name of the action staff take at the desk. An unpaid registration is a **Reservation**. Answers #309's Q2.
- **Entry** is not used for this record. One entry can be a whole team, and `docs/plans/registration.md` keeps the word for that.

### Status

One field, `RegistrationStatus`. *Supersedes* the `EntryFeePaid` flag in `docs/plans/registration.md`.

| Status | Meaning | From the Software |
| --- | --- | --- |
| Reserved | Holds a spot, has not paid | `CheckIns.Paid = 0` |
| Paid | Has paid | `CheckIns.Paid = 1` |

- **Paid says nothing about where or how.** The Tournament Director enters a bowler who paid through Pinwheel the same way as one who paid in line. A bowler who only reserved through Pinwheel is entered unpaid. The source is not recorded.
- **Paid does not prove the bowler arrived.** Someone who prepaid and never came stays Paid.
- **No-shows wait for #374**, the Complete Tournament page. Staff go through the unpaid registrations there and decide on fines (#321), before or after the tournament completes. Until then nothing marks anyone a no-show.
- **What this ticket must do for it:** keep an unpaid registration when the tournament completes. The Software deletes its own copy then, so ours is the only record. #374 keeps what staff recorded about it.
- Staff will be trained to leave a no-show's reservation in the Software and to delete one only when the bowler cancels. The Software gets no new prompt.
- Whether a paid bowler had reserved first is not recorded.
- Past no-shows cannot be recovered, because the Software has already deleted them.

### Scope

- Reservations come over as well as paid check-ins. Answers #309's Q1. Who sees them is for #310 and #367.
- The registration points to the bowler membership bought with it, by the website's own ID. The membership does not point back. *Supersedes* the note in #367.
- An entry NEBA pays for, an entry prepaid through Pinwheel and USBC's participation fee are added later, by the tickets that let staff set them (#318, #319). The Software stores none of them. *Supersedes* the comments on #309 that ask for them here.
- "Did not finish" (#309's Q5) is not in this ticket.
- The script loads every check-in in the Software. Answers #309's Q4. The first website port loaded every squad, so past check-ins have a squad to belong to.

### Entry count for the 1099-NEC pay page

- Paid registrations replace squad scores and the Baker count copied from the Software. The count is **the number of paid registrations**, for every format. One entry is one paid bowler in one squad: 20 Baker teams are 100 entries, so at $5 an entry the pay is $500. It is never divided by team size.
- This keeps #301's rule for what an entry is. Only the source changes. The tournament page still counts teams, so its number differs on purpose.

### Deletes

After a check-in or a membership is deleted, look in the Software for the other linked record, and delete ours only if theirs is gone.

| Deleted in the Software | Website |
| --- | --- |
| Check-in, membership too | Delete both |
| Check-in, membership kept | Delete the registration, keep the membership |
| Membership only | Delete the registration if its check-in is gone; otherwise clear the link |

The third row matters because the Software's schema script deletes a check-in when its membership is deleted (`FK_BowlerMembershipCheckIn`, `ON DELETE CASCADE`), and only the membership call is sent. This was read from the script, not checked on the live database.

### Access and importance

- No new permission or role. There are no pages, and `/legacy` has its own API key.
- Not treated as critical now. It becomes critical in the ticket where the website starts creating registrations. That ticket must agree targets for speed, simultaneous updates, security, downtime and retention.
- Two missed calls cannot be repaired once the tournament completes, because the Software then deletes its unpaid check-ins:
  - A missed add: the website never has the reservation.
  - A missed delete, when a bowler cancels: the website keeps the reservation, and it looks like a no-show. #374 must let staff mark one as not a no-show, which its rules already do.

## Phase 1: API

*Code draft, approved 2026-12-23. Nothing here has been compiled or run.*

### How the sync works

The Software sends the ID of the check-in row after every change to it. The website reads that row from the Software and updates its own registration. Each change goes over as it happens, so lane assignments can update live once #310 shows them.

| Route | Body | When |
| --- | --- | --- |
| `POST /legacy/registrations/new` | `{ "checkInId": 123 }` | A reservation or check-in is added |
| `POST /legacy/registrations/update` | `{ "checkInId": 123 }` | A reservation is paid, or a lane changes |
| `POST /legacy/registrations/delete` | `{ "checkInId": 123 }` | A reservation or check-in is deleted |

Rules the code below follows:

- New and update run the same job. If the row is gone, that job changes nothing: only a delete call deletes. A late update must not remove a reservation the Software cleared at completion.
- Delete confirms the row is gone. If it is still there, it runs the update instead.
- Calls can arrive in any order. A check-in that arrives before its membership is saved without the link, and the membership job adds it.
- A registration with no `LegacyId` was made on the website and is never changed or deleted by the sync.
- Completing a tournament needs no change: the Software sends no delete calls for the reservations it clears, so ours stay.
- Alerts and logs carry legacy IDs, never names.
- No cached query reads registrations, so nothing is evicted for them. No domain event: nothing listens yet, and #310 adds one with the live page.

### Domain

All in `src/Neba.Api/Features/Tournaments/Domain/`. The website project has an unrelated `RegistrationStatus` for whether online sign-up is open; leave it alone.

**`RegistrationId.cs`** (new)

```csharp
using StronglyTypedIds;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// Unique identifier for a registration.
/// </summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct RegistrationId;
```

**`RegistrationStatus.cs`** (new)

```csharp
using Ardalis.SmartEnum;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// Whether a <see cref="Registration"/> has been paid.
/// </summary>
public sealed class RegistrationStatus
    : SmartEnum<RegistrationStatus>
{
    /// <summary>
    /// Holds a spot in the squad and has not paid.
    /// </summary>
    public static readonly RegistrationStatus Reserved = new(nameof(Reserved), 0);

    /// <summary>
    /// Has paid. Does not say where or how, or that the bowler arrived.
    /// </summary>
    public static readonly RegistrationStatus Paid = new(nameof(Paid), 1);

    private RegistrationStatus(string name, int value)
        : base(name, value)
    { }
}
```

**`LaneAssignment.cs`** (new)

```csharp
using System.Globalization;

using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// The lane and spot a bowler starts a squad on, such as 12A.
/// </summary>
public sealed record LaneAssignment
{
    /// <summary>
    /// The highest lane number allowed.
    /// </summary>
    public const short MaxLaneNumber = 99;

    /// <summary>
    /// The most letters a spot can have.
    /// </summary>
    public const int MaxSpotLetterLength = 2;

    /// <summary>
    /// The lane number.
    /// </summary>
    public short LaneNumber { get; init; }

    /// <summary>
    /// The spot on the lane, one or two capital letters.
    /// </summary>
    public string SpotLetter { get; init; } = string.Empty;

    internal static ErrorOr<LaneAssignment> Create(short laneNumber, string spotLetter)
    {
        ArgumentNullException.ThrowIfNull(spotLetter);

        var letter = spotLetter.Trim().ToUpperInvariant();

        var valid = laneNumber is >= 1 and <= MaxLaneNumber
            && letter.Length is >= 1 and <= MaxSpotLetterLength
            && letter.All(char.IsAsciiLetterUpper);

        return valid
            ? new LaneAssignment { LaneNumber = laneNumber, SpotLetter = letter }
            : RegistrationErrors.InvalidLaneAssignment;
    }

    /// <inheritdoc />
    public override string ToString()
        => string.Create(CultureInfo.InvariantCulture, $"{LaneNumber}{SpotLetter}");
}
```

**`RegistrationErrors.cs`** (new)

```csharp
using ErrorOr;

namespace Neba.Api.Features.Tournaments.Domain;

internal static class RegistrationErrors
{
    public static Error InvalidLegacyId
        => Error.Validation(
            code: "Registration.LegacyId.Invalid",
            description: "The check-in's identifier must be greater than zero.");

    public static Error InvalidLaneAssignment
        => Error.Validation(
            code: "Registration.LaneAssignment.Invalid",
            description: "A lane assignment needs a lane number from 1 to 99 and one or two letters.");
}
```

**`Registration.cs`** (new)

The lane is optional, though the Software always has one, because the website will allow a bowler with no lane (D-14 in the design guide). Methods for staff to pay or move a registration wait for the ticket that needs them.

```csharp
using ErrorOr;

using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>
/// One bowler's place in one squad, reserved or paid.
/// </summary>
public sealed class Registration : AggregateRoot
{
    private Registration()
    { }

    /// <summary>
    /// Gets the unique identifier for this registration.
    /// </summary>
    public RegistrationId Id { get; private set; }

    /// <summary>
    /// Gets the squad the bowler is registered for.
    /// </summary>
    public SquadId SquadId { get; private set; }

    /// <summary>
    /// Gets the registered bowler.
    /// </summary>
    public BowlerId BowlerId { get; private set; }

    /// <summary>
    /// Gets whether the registration is reserved or paid.
    /// </summary>
    public RegistrationStatus Status { get; private set; } = RegistrationStatus.Reserved;

    /// <summary>
    /// Gets the bowler's starting lane and spot; null until one is assigned.
    /// </summary>
    public LaneAssignment? LaneAssignment { get; private set; }

    /// <summary>
    /// Gets the membership bought with this registration, if any.
    /// </summary>
    public BowlerMembershipId? BowlerMembershipId { get; private set; }

    /// <summary>
    /// Gets the check-in's identifier in the organization management software (nebamgmt-v3);
    /// null for registrations created in this system.
    /// </summary>
    public int? LegacyId { get; private set; }

    // EF-only navigations for the foreign keys in RegistrationConfiguration (same pattern as SquadScore).
    internal Squad Squad { get; private set; } = null!;
    internal Bowler Bowler { get; private set; } = null!;

    /// <summary>
    /// Copies a check-in from the organization management software as stored.
    /// </summary>
    internal static ErrorOr<Registration> CreateFromLegacy(
        int legacyId,
        SquadId squadId,
        BowlerId bowlerId,
        RegistrationStatus status,
        LaneAssignment? laneAssignment,
        BowlerMembershipId? bowlerMembershipId)
    {
        ArgumentNullException.ThrowIfNull(status);

        return legacyId <= 0
            ? RegistrationErrors.InvalidLegacyId
            : new Registration
            {
                Id = RegistrationId.New(),
                LegacyId = legacyId,
                SquadId = squadId,
                BowlerId = bowlerId,
                Status = status,
                LaneAssignment = laneAssignment,
                BowlerMembershipId = bowlerMembershipId
            };
    }

    /// <summary>
    /// Matches this registration to its check-in. Returns whether anything changed.
    /// </summary>
    internal bool UpdateFromLegacy(
        RegistrationStatus status,
        LaneAssignment? laneAssignment,
        BowlerMembershipId? bowlerMembershipId)
    {
        ArgumentNullException.ThrowIfNull(status);

        if (Status == status && LaneAssignment == laneAssignment && BowlerMembershipId == bowlerMembershipId)
        {
            return false;
        }

        Status = status;
        LaneAssignment = laneAssignment;
        BowlerMembershipId = bowlerMembershipId;

        return true;
    }
}
```

### Database

**`src/Neba.Api/Database/Configurations/RegistrationConfiguration.cs`** (new)

```csharp
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Database.Configurations;

internal sealed class RegistrationConfiguration : IEntityTypeConfiguration<Registration>
{
    public void Configure(EntityTypeBuilder<Registration> builder)
    {
        builder.ToTable("registrations", AppDbContext.DefaultSchema);

        builder.ConfigureShadowId();

        builder.Property(registration => registration.Id)
            .IsUlid();

        builder.HasAlternateKey(registration => registration.Id);

        builder.Property(registration => registration.SquadId)
            .IsUlid(SquadConfiguration.ForeignKeyName)
            .IsRequired();

        builder.HasOne(registration => registration.Squad)
            .WithMany()
            .HasForeignKey(registration => registration.SquadId)
            .HasPrincipalKey(squad => squad.Id)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(registration => registration.BowlerId)
            .IsUlid(BowlerConfiguration.ForeignKeyName)
            .IsRequired();

        builder.HasOne(registration => registration.Bowler)
            .WithMany()
            .HasForeignKey(registration => registration.BowlerId)
            .HasPrincipalKey(bowler => bowler.Id)
            .OnDelete(DeleteBehavior.Cascade);

        // One registration per bowler per squad.
        builder.HasIndex(registration => new { registration.SquadId, registration.BowlerId })
            .IsUnique();

        builder.Property(registration => registration.Status)
            .HasColumnName("status")
            .IsRequired();

        // Not unique per squad: two bowlers can hold one spot for a moment while staff swap them.
        builder.ComplexProperty(registration => registration.LaneAssignment, lane =>
        {
            lane.Property(assignment => assignment.LaneNumber)
                .HasColumnName("lane_number");

            lane.Property(assignment => assignment.SpotLetter)
                .HasColumnName("spot_letter")
                .HasMaxLength(LaneAssignment.MaxSpotLetterLength);
        });

        // Nullable ID: mapped by hand, as Tournament.PreviousTournamentId is.
        builder.Property(registration => registration.BowlerMembershipId)
            .HasColumnName("bowler_membership_id")
            .HasMaxLength(26)
            .IsFixedLength();

        // SetNull, so either record can be deleted first.
        builder.HasOne<BowlerMembership>()
            .WithMany()
            .HasForeignKey(registration => registration.BowlerMembershipId)
            .HasPrincipalKey(membership => membership.Id)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(registration => registration.LegacyId)
            .ValueGeneratedNever();

        builder.HasIndex(registration => registration.LegacyId)
            .IsUnique()
            .AreNullsDistinct();
    }
}
```

**`AppDbContext.cs`** (edit), after `SquadScores`:

```csharp
    public DbSet<Registration> Registrations
        => Set<Registration>();

    // OnModelCreating, after SquadScoreConfiguration. Configurations are listed one by one, not scanned.
        modelBuilder.ApplyConfiguration(new RegistrationConfiguration());

    // ConfigureConventions, after SquadScoreId
        configurationBuilder.Properties<RegistrationId>()
            .HaveConversion<UlidTypedIdConverter<RegistrationId>>();
```

**`src/Neba.Api/Auditing/AuditingConfiguration.cs`** (edit). Auditing is by list, so add `typeof(Registration)` to `AppDbContextAuditedTypes`, after `typeof(SquadScore)`. Without it no change or delete is recorded.

**Migration `AddRegistrations`.** Generate it, then put the columns in this order by hand: `id`, `domain_id`, `squad_id`, `bowler_id`, `status`, `lane_number`, `spot_letter`, `bowler_membership_id`, `legacy_id`. Check that `lane_number` and `spot_letter` come out nullable.

**Migration `DropTournamentPaidEntryCount`.** Drops `paid_entry_count`, `paid_entry_count_copied_at_utc` and the check constraint `ck_tournaments_paid_entry_count_nonnegative` from `app.tournaments`. It ships with the entry count change below, not with the first migration. The stored counts are lost. Registrations give a new count, which may differ, so the go-live steps write the old ones down first.

Deleting a squad, tournament or bowler on the website deletes its registrations, as it does squad scores today.

### Legacy sync

**`src/Neba.Api/Legacy/Registrations/NewRegistration.cs`** (new)

```csharp
using FluentValidation;

using Hangfire;

using Microsoft.AspNetCore.Mvc;

namespace Neba.Api.Legacy.Registrations;

internal static class NewRegistrationEndpoint
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapNewRegistration()
        {
            app.MapPost("/registrations/new", (
                NewRegistrationRequest request,
                [FromServices] IValidator<NewRegistrationRequest> validator,
                [FromServices] IBackgroundJobClient jobs) =>
            {
                var validation = validator.Validate(request);
                if (!validation.IsValid)
                {
                    return Results.ValidationProblem(validation.ToDictionary());
                }

                // Not delayed, unlike memberships: lanes must be current while a squad checks in.
                jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(request.CheckInId, CancellationToken.None));

                return Results.Accepted();
            });
        }
    }
}

internal sealed record NewRegistrationRequest(int CheckInId);

internal sealed class NewRegistrationRequestValidator
    : AbstractValidator<NewRegistrationRequest>
{
    public NewRegistrationRequestValidator()
    {
        RuleFor(request => request.CheckInId)
            .GreaterThan(0);
    }
}
```

**`UpdateRegistration.cs`** and **`DeleteRegistration.cs`** (new) are the same file with these differences:

| | Update | Delete |
| --- | --- | --- |
| Classes | `UpdateRegistrationEndpoint`, `UpdateRegistrationRequest`, `UpdateRegistrationRequestValidator` | `DeleteRegistrationEndpoint`, `DeleteRegistrationRequest`, `DeleteRegistrationRequestValidator` |
| Map method | `MapUpdateRegistration` | `MapDeleteRegistration` |
| Route | `/registrations/update` | `/registrations/delete` |
| Job call | `job.UpsertAsync(...)` | `job.DeleteAsync(...)` |

**`LegacyRegistrationMapping.cs`** (new)

```csharp
using System.Globalization;
using System.Text.RegularExpressions;

using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Legacy.Registrations;

internal sealed record LegacyCheckInRow(int Id, int BowlerId, int SquadId, bool Paid, string? Assignment, int? MembershipId);

// How a Software check-in's columns become website values.
internal static partial class LegacyRegistrationMapping
{
    public static RegistrationStatus MapStatus(bool paid)
        => paid ? RegistrationStatus.Paid : RegistrationStatus.Reserved;

    // "12A" or "12AA". Null when it cannot be read.
    public static LaneAssignment? MapLane(string? assignment)
    {
        var match = LanePattern().Match(assignment?.Trim() ?? string.Empty);

        if (!match.Success)
        {
            return null;
        }

        var lane = LaneAssignment.Create(
            short.Parse(match.Groups["lane"].Value, CultureInfo.InvariantCulture),
            match.Groups["spot"].Value);

        return lane.IsError ? null : lane.Value;
    }

    [GeneratedRegex(@"\A(?<lane>[0-9]{1,2})(?<spot>[A-Za-z]{1,2})\z", RegexOptions.CultureInvariant)]
    private static partial Regex LanePattern();
}
```

**`RegistrationSyncJob.cs`** (new)

```csharp
using System.Data;
using System.Globalization;

using Dapper;

using Hangfire;

using Microsoft.EntityFrameworkCore;

using Neba.Api.BackgroundJobs;
using Neba.Api.Caching;
using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Memberships.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Bowlers;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Legacy.Registrations;

internal sealed class RegistrationSyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IKeyedLockProvider locks,
    IBackgroundJobClient jobs,
    IFusionCache cache,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<RegistrationSyncJob> logger)
{
    private static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    // A missing squad or bowler fails once per check-in; staff need to hear about each once a day.
    private static readonly TimeSpan RepeatAlertInterval = TimeSpan.FromDays(1);

    public async Task UpsertAsync(int legacyCheckInId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();
        using var held = await LockAsync(legacyCheckInId, ct);

        var row = await ReadAsync(legacyCheckInId);

        if (row is null)
        {
            // Only a delete call deletes. The Software clears unpaid check-ins when a tournament completes,
            // and the website keeps those.
            logger.LogLegacyCheckInNotFound(legacyCheckInId);
            return;
        }

        await ApplyAsync(row, ct);
    }

    public async Task DeleteAsync(int legacyCheckInId, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();
        using var held = await LockAsync(legacyCheckInId, ct);

        var row = await ReadAsync(legacyCheckInId);

        if (row is not null)
        {
            // Still in the Software, so match it instead of deleting.
            logger.LogLegacyCheckInStillExists(legacyCheckInId);
            await ApplyAsync(row, ct);
            return;
        }

        var registration = await db.Registrations.SingleOrDefaultAsync(r => r.LegacyId == legacyCheckInId, ct);

        if (registration is null)
        {
            logger.LogRegistrationAlreadyDeleted(legacyCheckInId);
            return;
        }

        var place = await db.Registrations
            .Where(r => r.Id == registration.Id)
            .Select(r => new { LegacySquadId = r.Squad.LegacyId, LegacyBowlerId = r.Bowler.LegacyId })
            .SingleAsync(ct);

        await RemoveAsync(registration, ct);

        if (place.LegacySquadId is { } legacySquadId && place.LegacyBowlerId is { } legacyBowlerId)
        {
            await QueueOtherCheckInAsync(legacySquadId, legacyBowlerId);
        }
    }

    // The bowler may have a second check-in in the squad, refused as a duplicate while this one held the place.
    private async Task QueueOtherCheckInAsync(int legacySquadId, int legacyBowlerId)
    {
#pragma warning disable DAP005
        var checkInIds = await legacyConnection.QueryAsync<int>(
            "SELECT Id FROM CheckIns WHERE SquadId = @SquadId AND BowlerId = @BowlerId ORDER BY Id",
            new { SquadId = legacySquadId, BowlerId = legacyBowlerId });
#pragma warning restore DAP005

        foreach (var checkInId in checkInIds)
        {
            jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(checkInId, CancellationToken.None));
        }
    }

    private async Task ApplyAsync(LegacyCheckInRow row, CancellationToken ct)
    {
        var squad = await db.Set<Squad>()
            .Where(s => s.LegacyId == row.SquadId)
            .Select(s => new { s.Id })
            .SingleOrDefaultAsync(ct);

        if (squad is null)
        {
            logger.LogLegacySquadNotSyncedForRegistration(row.SquadId, row.Id);
            await AlertUnknownSquadAsync(row, ct);
            return;
        }

        var bowler = await db.Set<Bowler>()
            .Where(b => b.LegacyId == row.BowlerId)
            .Select(b => new { b.Id })
            .SingleOrDefaultAsync(ct);

        BowlerId bowlerId;
        var bowlerCreated = false;

        if (bowler is not null)
        {
            bowlerId = bowler.Id;
        }
        else
        {
            // A new bowler's own call may still be running. If both create the bowler, the unique LegacyId index
            // fails one of them and Hangfire's retry finds the bowler.
            var created = await CreateBowlerAsync(row, ct);

            if (created is null)
            {
                return;
            }

            bowlerId = created.Id;
            bowlerCreated = true;
        }

        var existing = await db.Registrations.SingleOrDefaultAsync(r => r.LegacyId == row.Id, ct);

        if (existing is not null && (existing.BowlerId != bowlerId || existing.SquadId != squad.Id))
        {
            // The Software's bowler merge moves a check-in to another bowler. Saved with the bowler above, if new.
            db.Registrations.Remove(existing);
            await db.SaveChangesAsync(ct);
            existing = null;

            if (bowlerCreated)
            {
                // Saved just now, so a retry would find the bowler and skip this.
                await AfterBowlerCreatedAsync(row.BowlerId, ct);
                bowlerCreated = false;
            }
        }

        if (existing is null && !await ClearSpotAsync(row, squad.Id, bowlerId, ct))
        {
            return;
        }

        var status = LegacyRegistrationMapping.MapStatus(row.Paid);
        var lane = LegacyRegistrationMapping.MapLane(row.Assignment);

        if (lane is null)
        {
            logger.LogLegacyLaneUnreadable(row.Id);
        }

        var membershipId = await FindMembershipAsync(row, ct);

        if (existing is null)
        {
            var registration = Registration.CreateFromLegacy(row.Id, squad.Id, bowlerId, status, lane, membershipId);

            if (registration.IsError)
            {
                logger.LogRegistrationApplyFailed(row.Id, registration.FirstError.Code);
                return;
            }

            db.Registrations.Add(registration.Value);
        }
        else
        {
            existing.UpdateFromLegacy(status, lane, membershipId);
        }

        // Writes nothing when the registration already matches.
        await db.SaveChangesAsync(ct);

        if (bowlerCreated)
        {
            await AfterBowlerCreatedAsync(row.BowlerId, ct);
        }
    }

    private async Task AfterBowlerCreatedAsync(int legacyBowlerId, CancellationToken ct)
    {
        await cache.RemoveByTagAsync(CacheDescriptors.Bowlers.Tag, token: ct);
        jobs.Enqueue<BowlerSsnSyncJob>(job => job.SyncAsync(legacyBowlerId, CancellationToken.None));
    }

    // A bowler has one registration per squad. Returns false when another one holds the place and must stay.
    private async Task<bool> ClearSpotAsync(LegacyCheckInRow row, SquadId squadId, BowlerId bowlerId, CancellationToken ct)
    {
        var other = await db.Registrations
            .SingleOrDefaultAsync(r => r.SquadId == squadId && r.BowlerId == bowlerId, ct);

        if (other is null)
        {
            return true;
        }

        if (other.LegacyId is { } otherLegacyId && await ReadAsync(otherLegacyId) is null)
        {
            // Deleted and added again; the first check-in's delete call is still on its way.
            await RemoveAsync(other, ct);
            return true;
        }

        logger.LogDuplicateRegistration(row.Id, other.LegacyId);

        await manualInterventionNotifier.NotifyAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Bowler registered twice in one squad",
                "The website already has a registration for this bowler in this squad and kept it. If the Software has two check-ins, delete the wrong one there.",
                new Dictionary<string, string>
                {
                    ["LegacyCheckInId"] = Text(row.Id),
                    ["KeptLegacyCheckInId"] = other.LegacyId is { } kept ? Text(kept) : "None (made on the website)",
                    ["LegacySquadId"] = Text(row.SquadId),
                    ["LegacyBowlerId"] = Text(row.BowlerId)
                }),
            ct);

        return false;
    }

    // Also deletes the membership bought with it, but only when the Software no longer has that membership.
    private async Task RemoveAsync(Registration registration, CancellationToken ct)
    {
        if (registration.BowlerMembershipId is { } membershipId)
        {
            var membership = await db.Set<BowlerMembership>().SingleOrDefaultAsync(m => m.Id == membershipId, ct);

            if (membership?.LegacyId is { } legacyMembershipId && !await MembershipExistsAsync(legacyMembershipId))
            {
                db.Set<BowlerMembership>().Remove(membership);
            }
        }

        // Not ExecuteDeleteAsync: it skips Audit.EntityFramework, so no audit event would record the delete.
        db.Registrations.Remove(registration);
        await db.SaveChangesAsync(ct);
    }

    private async Task<BowlerMembershipId?> FindMembershipAsync(LegacyCheckInRow row, CancellationToken ct)
    {
        if (row.MembershipId is not { } legacyMembershipId)
        {
            return null;
        }

        var membership = await db.Set<BowlerMembership>()
            .Where(m => m.LegacyId == legacyMembershipId)
            .Select(m => new { m.Id })
            .SingleOrDefaultAsync(ct);

        if (membership is null)
        {
            // Normal for a membership bought just now: BowlerMembershipSyncJob adds the link when it saves it.
            logger.LogMembershipNotSyncedForRegistration(legacyMembershipId, row.Id);
        }

        return membership?.Id;
    }

    private async Task<Bowler?> CreateBowlerAsync(LegacyCheckInRow checkIn, CancellationToken ct)
    {
#pragma warning disable DAP005
        var row = await legacyConnection.QuerySingleOrDefaultAsync<LegacyBowlerRow>(
            $"""
            SELECT
                {LegacyBowlerRow.SelectColumns}
            FROM
                Bowlers
            WHERE
                Id = @Id
            """,
            new { Id = checkIn.BowlerId });
#pragma warning restore DAP005

        if (row is null)
        {
            logger.LogLegacyBowlerMissingForRegistration(checkIn.BowlerId, checkIn.Id);
            await AlertBowlerNotCreatedAsync(checkIn, ct);
            return null;
        }

        var created = LegacyBowlerMapping.CreateBowler(row, logger);

        if (created.IsError)
        {
            logger.LogRegistrationApplyFailed(checkIn.Id, created.FirstError.Code);
            await AlertBowlerNotCreatedAsync(checkIn, ct);
            return null;
        }

        // Alert before saving, as NewBowlerSyncJob does: a retry after the save would skip this.
        if (created.Value.ContactProblems.Count > 0)
        {
            await manualInterventionNotifier.NotifyAsync(
                LegacyContactAlerts.Create(checkIn.BowlerId, created.Value.ContactProblems), ct);
        }

        db.Set<Bowler>().Add(created.Value.Bowler);

        return created.Value.Bowler;
    }

    private Task AlertBowlerNotCreatedAsync(LegacyCheckInRow row, CancellationToken ct)
        => AlertOnceADayAsync(
            $"registration-bowler-not-created:{Text(row.BowlerId)}",
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Registration skipped: bowler could not be created",
                "This check-in's bowler is not on the website and could not be created from the Software. Fix the bowler there, then send the squad's registrations again. This alert is sent once a day for each bowler.",
                new Dictionary<string, string>
                {
                    ["LegacyCheckInId"] = Text(row.Id),
                    ["LegacyBowlerId"] = Text(row.BowlerId)
                }),
            ct);

    private Task AlertUnknownSquadAsync(LegacyCheckInRow row, CancellationToken ct)
        => AlertOnceADayAsync(
            $"registration-unknown-squad:{Text(row.SquadId)}",
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Registrations skipped: squad not on the website",
                "Check-ins arrived for a squad the website does not have. Send the New Tournament job again, then the squad's registrations. This alert is sent once a day for each squad.",
                new Dictionary<string, string>
                {
                    ["LegacySquadId"] = Text(row.SquadId),
                    ["LegacyCheckInId"] = Text(row.Id)
                }),
            ct);

    // The alert is sent inside the factory: if sending fails nothing is stored, and the next check-in tries again.
    private async Task AlertOnceADayAsync(string key, DiscordAlert alert, CancellationToken ct)
        => await cache.GetOrSetAsync<bool>(
            key,
            async (_, token) =>
            {
                await manualInterventionNotifier.NotifyAsync(alert, token);
                return true;
            },
            new FusionCacheEntryOptions(RepeatAlertInterval),
            token: ct);

    // Two calls for one check-in never overlap. A timeout throws so Hangfire tries again.
    private async Task<IDisposable> LockAsync(int legacyCheckInId, CancellationToken ct)
        => await locks.TryAcquireAsync($"registration-sync:{Text(legacyCheckInId)}", LockWait, ct)
            ?? throw new InvalidOperationException($"Another sync holds legacy check-in {Text(legacyCheckInId)}.");

    private async Task<LegacyCheckInRow?> ReadAsync(int legacyCheckInId)
    {
        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        return await legacyConnection.QuerySingleOrDefaultAsync<LegacyCheckInRow>(
            """
            SELECT
                Id,
                BowlerId,
                SquadId,
                Paid,
                Assignment,
                MembershipDue_Id AS MembershipId
            FROM
                CheckIns
            WHERE
                Id = @Id
            """,
            new { Id = legacyCheckInId });
#pragma warning restore DAP005
    }

    private async Task<bool> MembershipExistsAsync(int legacyMembershipId)
    {
#pragma warning disable DAP005
        return await legacyConnection.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM BowlerMemberships WHERE Id = @Id",
            new { Id = legacyMembershipId }) > 0;
#pragma warning restore DAP005
    }

    private static string Text(int value)
        => value.ToString(CultureInfo.InvariantCulture);
}

internal static partial class RegistrationSyncJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Legacy check-in {LegacyCheckInId} is not in the Software; nothing to update.")]
    public static partial void LogLegacyCheckInNotFound(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Delete called for legacy check-in {LegacyCheckInId}, but the Software still has it; updating the registration instead.")]
    public static partial void LogLegacyCheckInStillExists(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "No registration for legacy check-in {LegacyCheckInId}; nothing to delete.")]
    public static partial void LogRegistrationAlreadyDeleted(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy squad {LegacySquadId} (for check-in {LegacyCheckInId}) is not on the website; skipping sync.")]
    public static partial void LogLegacySquadNotSyncedForRegistration(this ILogger<RegistrationSyncJob> logger, int legacySquadId, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy bowler {LegacyBowlerId} (for check-in {LegacyCheckInId}) is not in the Software; skipping sync.")]
    public static partial void LogLegacyBowlerMissingForRegistration(this ILogger<RegistrationSyncJob> logger, int legacyBowlerId, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Legacy membership {LegacyBowlerMembershipId} (for check-in {LegacyCheckInId}) is not on the website yet; saving the registration without it.")]
    public static partial void LogMembershipNotSyncedForRegistration(this ILogger<RegistrationSyncJob> logger, int legacyBowlerMembershipId, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "The lane on legacy check-in {LegacyCheckInId} could not be read; saving the registration without one.")]
    public static partial void LogLegacyLaneUnreadable(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Legacy check-in {LegacyCheckInId} repeats a bowler in a squad; kept the registration for check-in {KeptLegacyCheckInId}.")]
    public static partial void LogDuplicateRegistration(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId, int? keptLegacyCheckInId);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Could not apply legacy check-in {LegacyCheckInId}: {ErrorCode}.")]
    public static partial void LogRegistrationApplyFailed(this ILogger<RegistrationSyncJob> logger, int legacyCheckInId, string errorCode);
}
```

**`src/Neba.Api/Legacy/BowlerMemberships/BowlerMembershipSyncJob.cs`** (edit)

Add `using Neba.Api.Legacy.Registrations;`. At the end of `UpsertAsync`, after the save and the new-bowler block:

```csharp
        if (outcome == LegacyMembershipOutcome.Created)
        {
            await QueueRegistrationLinkAsync(legacyId);
        }
```

```csharp
    // The check-in that bought this membership usually syncs first and is saved without the link.
    private async Task QueueRegistrationLinkAsync(int legacyId)
    {
#pragma warning disable DAP005
        var checkInIds = await legacyConnection.QueryAsync<int>(
            "SELECT Id FROM CheckIns WHERE MembershipDue_Id = @Id",
            new { Id = legacyId });
#pragma warning restore DAP005

        foreach (var checkInId in checkInIds)
        {
            jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(checkInId, CancellationToken.None));
        }
    }
```

In `DeleteAsync`, the lines from the `Remove` call to the end become:

```csharp
        // Read first: the delete clears the link.
        var linkedCheckInIds = await db.Registrations
            .Where(r => r.BowlerMembershipId == existing.Id && r.LegacyId != null)
            .Select(r => r.LegacyId!.Value)
            .ToListAsync(ct);

        // Not ExecuteDeleteAsync: it skips Audit.EntityFramework, so no audit event would record the delete.
        db.Set<BowlerMembership>().Remove(existing);
        await db.SaveChangesAsync(ct);

        // The Software can delete the check-in with its membership and send no call for it. The job deletes the
        // registration only if the check-in is gone.
        foreach (var checkInId in linkedCheckInIds)
        {
            jobs.Enqueue<RegistrationSyncJob>(job => job.DeleteAsync(checkInId, CancellationToken.None));
        }
```

When staff delete a check-in and its membership together, both delete jobs can remove the same membership at once. One save fails, Hangfire runs it again, and it finds nothing left to delete.

**`src/Neba.Api/Legacy/Sync/RegistrationWeeklySyncJob.cs`** (new)

Catches calls that did not arrive. It finds the check-ins to look at and queues the jobs above, so the rules live in one place.

```csharp
using System.Data;
using System.Globalization;

using Dapper;

using Hangfire;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Discord;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Legacy.Registrations;

namespace Neba.Api.Legacy.Sync;

internal sealed class RegistrationWeeklySyncJob(
    AppDbContext db,
    IDbConnection legacyConnection,
    IBackgroundJobClient jobs,
    IManualInterventionNotifier manualInterventionNotifier,
    ILogger<RegistrationWeeklySyncJob> logger)
{
    // After the bowler, membership and SSN steps.
    public static readonly TimeSpan StartDelay = TimeSpan.FromMinutes(45);

    // More than this and the port script has not run, or something is badly wrong: a person decides.
    internal const int MaxMissingPerRun = 500;

    internal const int MaxDeletesPerRun = 10;

    public async Task SyncAsync(DateTime since, CancellationToken ct)
    {
        using var _ = LegacyActor.EnterActorScope();

        // See NewBowlerSyncJob.SyncAsync for the rationale on suppressing DAP005 here.
#pragma warning disable DAP005
        var software = (await legacyConnection.QueryAsync<CheckInKey>(
            """
            SELECT
                Id,
                BowlerId,
                SquadId,
                CAST(CASE WHEN Audit_UpdatedTimestamp >= @Since THEN 1 ELSE 0 END AS bit) AS Changed
            FROM
                CheckIns
            """,
            new { Since = since })).ToList();
#pragma warning restore DAP005

        // Registrations made on the website (null LegacyId) are never in this list.
        var website = await db.Registrations.AsNoTracking()
            .Where(r => r.LegacyId != null)
            .Select(r => new WebsiteRow { LegacyId = r.LegacyId!.Value, Status = r.Status, LegacySquadId = r.Squad.LegacyId, LegacyBowlerId = r.Bowler.LegacyId })
            .ToListAsync(ct);

        if (software.Count == 0 && website.Count > 0)
        {
            await AlertAsync("the Software returned no check-ins; check the connection and database", [], ct);
            return;
        }

        var websiteBowlers = website.ToDictionary(row => row.LegacyId, row => row.LegacyBowlerId);
        var softwareIds = software.Select(row => row.Id).ToHashSet();

        // A known duplicate is not missing: the website holds the bowler's other check-in in that squad.
        var held = software
            .Where(row => websiteBowlers.ContainsKey(row.Id))
            .Select(row => (row.BowlerId, row.SquadId))
            .ToHashSet();

        // The Software's bowler merge moves check-ins without touching the timestamp, so compare the bowler too.
        var changed = software
            .Where(row => websiteBowlers.TryGetValue(row.Id, out var bowlerId) && (row.Changed || bowlerId != row.BowlerId))
            .Select(row => row.Id)
            .ToList();
        var notOnWebsite = software
            .Where(row => !websiteBowlers.ContainsKey(row.Id) && !held.Contains((row.BowlerId, row.SquadId)))
            .ToList();

        // These cannot load until the squad is on the website, so they are not queued and do not count toward the limit.
        // Only recent ones alert: past ones would repeat every Monday.
        var websiteSquadIds = (await db.Set<Squad>()
            .Where(squad => squad.LegacyId != null)
            .Select(squad => squad.LegacyId!.Value)
            .ToListAsync(ct)).ToHashSet();
        var noSquad = notOnWebsite.Where(row => !websiteSquadIds.Contains(row.SquadId)).ToList();
        var noSquadChanged = noSquad.Where(row => row.Changed).Select(row => row.Id).ToList();
        var missing = notOnWebsite.Where(row => websiteSquadIds.Contains(row.SquadId)).Select(row => row.Id).ToList();
        var extra = await FindExtraAsync(website.Where(row => !softwareIds.Contains(row.LegacyId)));

        logger.LogRegistrationWeeklySync(software.Count, website.Count, changed.Count, missing.Count, noSquad.Count, extra.Count);

        if (noSquadChanged.Count > 0)
        {
            await AlertAsync("their squads are not on the website", noSquadChanged, ct);
        }

        if (missing.Count > MaxMissingPerRun)
        {
            await AlertAsync($"more than {MaxMissingPerRun} check-ins are missing from the website; run the registration port script if it has not run", missing, ct);
            missing = [];
        }

        if (extra.Count > MaxDeletesPerRun)
        {
            await AlertAsync($"more than {MaxDeletesPerRun} registrations are no longer in the Software; none were deleted", extra, ct);
            extra = [];
        }

        foreach (var id in changed.Concat(missing))
        {
            jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(id, CancellationToken.None));
        }

        foreach (var id in extra)
        {
            jobs.Enqueue<RegistrationSyncJob>(job => job.DeleteAsync(id, CancellationToken.None));
        }
    }

    // The Software clears unpaid check-ins when a tournament completes. The website keeps those on purpose.
    private async Task<List<int>> FindExtraAsync(IEnumerable<WebsiteRow> notInSoftware)
    {
#pragma warning disable DAP005
        var completedSquadIds = (await legacyConnection.QueryAsync<int>(
            """
            SELECT
                squad.Id
            FROM
                (
                    SELECT Id, TournamentId FROM Squads_SinglesSquad
                    UNION ALL
                    SELECT Id, TournamentId FROM Squads_TeamSquad
                ) squad
            INNER JOIN Tournaments tournament ON tournament.Id = squad.TournamentId
            WHERE
                tournament.Completed = 1
            """)).ToHashSet();
#pragma warning restore DAP005

        return [.. notInSoftware
            .Where(row => row.Status != RegistrationStatus.Reserved
                || row.LegacySquadId is not { } squadId
                || !completedSquadIds.Contains(squadId))
            .Select(row => row.LegacyId)];
    }

    private Task AlertAsync(string reason, List<int> ids, CancellationToken ct)
    {
        logger.LogRegistrationWeeklySyncGuardTripped(reason, ids.Count);

        return manualInterventionNotifier.NotifyAsync(
            new DiscordAlert(
                DiscordAlertSeverity.Warning,
                "Registrations skipped in weekly sync",
                $"Some registrations were left alone: {reason}.",
                new Dictionary<string, string>
                {
                    ["Count"] = ids.Count.ToString(CultureInfo.InvariantCulture),
                    ["LegacyCheckInIds"] = DiscordFieldFormatter.JoinIds(ids)
                }),
            ct);
    }

    private sealed record CheckInKey(int Id, int BowlerId, int SquadId, bool Changed);

    private sealed record WebsiteRow
    {
        public required int LegacyId { get; init; }
        public required RegistrationStatus Status { get; init; }
        public required int? LegacySquadId { get; init; }
        public required int? LegacyBowlerId { get; init; }
    }
}

internal static partial class RegistrationWeeklySyncJobLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Weekly registration sync: {SoftwareCount} check-ins in the Software, {WebsiteCount} on the website; {Changed} changed, {Missing} missing, {NoSquad} with no squad here, {Extra} extra.")]
    public static partial void LogRegistrationWeeklySync(this ILogger<RegistrationWeeklySyncJob> logger, int softwareCount, int websiteCount, int changed, int missing, int noSquad, int extra);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Weekly registration sync left {Count} registrations alone: {Reason}.")]
    public static partial void LogRegistrationWeeklySyncGuardTripped(this ILogger<RegistrationWeeklySyncJob> logger, string reason, int count);
}
```

**Registration of the above** (edits)

```csharp
// WeeklyLegacySync.Tables, last entry
        // 45 minutes after the bowler step, so bowlers and memberships exist first.
        (jobs, since) => jobs.Schedule<RegistrationWeeklySyncJob>(
            job => job.SyncAsync(since, CancellationToken.None), RegistrationWeeklySyncJob.StartDelay),

// LegacyEndpoints.MapLegacyEndpoints, after the membership routes
            app.MapNewRegistration();
            app.MapUpdateRegistration();
            app.MapDeleteRegistration();

// LegacyConfiguration.AddLegacy, after the membership validators
            builder.Services.AddScoped<IValidator<NewRegistrationRequest>, NewRegistrationRequestValidator>();
            builder.Services.AddScoped<IValidator<UpdateRegistrationRequest>, UpdateRegistrationRequestValidator>();
            builder.Services.AddScoped<IValidator<DeleteRegistrationRequest>, DeleteRegistrationRequestValidator>();
```

The Software's `Scripts/Merge Bowler.sql` moves check-ins with raw SQL: no call and no new timestamp. The weekly job compares bowlers, so it corrects them the next Monday.

### Entry count for the 1099-NEC pay page

**`TaxPayEntryCountReader.cs`** (edit). Command 2 and `ToFacts` become:

```csharp
        // Command 2: paid registrations per tournament. A bowler has one registration per squad, so rows are not repeated.
        var paid = await inYear
            // Copies TournamentEarningsRules.Counts. Only a Completed or Truncated tournament counts.
            .Where(tournament => tournament.Status == TournamentStatus.Completed || tournament.Status == TournamentStatus.Truncated)
            .SelectMany(tournament => tournament.Squads.Select(squad => new { TournamentId = tournament.Id, SquadId = squad.Id }))
            .Join(
                appDbContext.Registrations.AsNoTracking()
                    .Where(registration => registration.Status == RegistrationStatus.Paid),
                squad => squad.SquadId,
                registration => registration.SquadId,
                (squad, registration) => squad.TournamentId)
            .GroupBy(tournamentId => tournamentId)
            .Select(registrations => new { TournamentId = registrations.Key, Bowlers = registrations.Count() })
            .ToDictionaryAsync(row => row.TournamentId, row => row.Bowlers, cancellationToken);

        return [.. tournaments.Select(row => ToFacts(row, paid))];
    }

    // An entry is one paid bowler in one squad, so a Baker team is five. Never divided by team size.
    private static TaxPayTournamentFacts ToFacts(TournamentRow row, IReadOnlyDictionary<TournamentId, int> paid)
        => new(
            row.Id, row.Name, row.EndDate, row.Type, row.Status, row.ResultsRecorded,
            paid.GetValueOrDefault(row.Id),
            TaxPayEntrySource.Registrations);
```

Drop `PaidEntryCount` from `TournamentRow` and its projection. The class summary becomes: "One line per tournament ending in a tax year, with its entry count: one per paid registration. Read fresh on every request; never cached."

**Types that shrink** (edits)

```csharp
// TaxPayEntrySource: SquadScores and SoftwareCheckIns go
    public static readonly TaxPayEntrySource Registrations = new(TaxPayEntrySourceValues.Registrations, 0);

// TaxPayEntrySourceValues: both old constants go
    /// <summary>Counted from the tournament's paid registrations.</summary>
    public const string Registrations = "registrations";

// TaxPayCountGap.CountMissing and TaxPayCountGapValues.CountMissing go

// TaxPayTournamentFacts: Entries is never null now; the summary loses its Baker sentence
    int Entries,

// TaxPayCountRules.Gap loses the CountMissing arm; Total becomes
        return facts.Where(f => TournamentEarningsRules.Counts(f.Status)).Sum(f => f.Entries);

// TaxPayTournamentEntryResponse (and the query's DTO)
    /// <summary>Its entries: one per paid registration.</summary>
    /// <example>48</example>
    public required int Entries { get; init; }
    // Source's example becomes: registrations
```

`GetTaxPayEntryCountSummary`: the example's `Source` becomes `TaxPayEntrySourceValues.Registrations`, and the description becomes "Returns each tournament that ends in the year with its entries, and the total. An entry is one paid bowler in one squad. A tournament that has not finished or has no results is named and keeps the total from being final. Requires the Tax.ViewReadiness permission."

**Website, same commit so it compiles.** `TaxPayDisplay.cs`: `SourceLabel` keeps one arm, `TaxPayEntrySourceValues.Registrations => "Paid registrations"`. The `CountMissing` arms of `GapLabel` and `GapNotice` go. `Entries(int?)` becomes `Entries(int entries) => TaxEarningsDisplay.Number(entries)`.

**Removed**, all marked temporary in the code for this moment:

- `SyncPaidEntryCountJob.cs`, `SyncPaidEntryCountEndpoint.cs`, `SyncPaidEntryCountJobLogMessages.cs`, and `MapSyncPaidEntryCount()` in `LegacyEndpoints`.
- The Baker step in `CompleteTournamentSyncJob`.
- `Tournament.PaidEntryCount`, `PaidEntryCountCopiedAtUtc`, `RecordPaidEntryCount`, both `TournamentErrors.PaidEntryCount*` errors, `TournamentErrors.NotFinished` (nothing else uses it), and the two properties and the check constraint in `TournamentConfiguration`.

`TruncateToMicroseconds` in `Tournament` stays: other code uses it.

What staff will see:

- A count changes where someone paid and never bowled, or bowled without being marked paid.
- An amount saved with an old count is marked for staff to save again, as the page does today.
- Until the script has run, past tournaments count zero.

### Port script

**`data-migration/v1.6.0- Registration Port.linq`** (new). Copy the `<Query>` header from `v1.5.0- Bowler Contact Port.linq` and add `<NuGetReference>Ulid</NuGetReference>`.

```csharp
using Microsoft.Data.SqlClient;

// One-time port of the Software's check-ins (dbo.CheckIns) into the website (app.registrations).
//
// The rules restate Neba.Api's LegacyRegistrationMapping and RegistrationSyncJob
// (docs/plans/registrations-from-software.md); this script cannot reference Neba.Api.
//
// - Paid = 1 => Paid, else Reserved. Lane "12A" or "12AA", lanes 1 to 99 => number and letters; anything else => no lane, reported.
// - Squads, bowlers and memberships are matched by LegacyId. A check-in with no squad or bowler is not loaded.
//   A membership that is not on the website leaves the link empty and is reported.
// - A bowler has one registration per squad. Two check-ins for one place stop a commit until SkippedCheckIns
//   names the ones to leave out.
// - Safe to run again: a check-in whose LegacyId is already there is skipped. It never updates or deletes.
// - Commit = false is a dry run. One SaveChanges, so a commit is all or nothing.
//
// Order at release: deploy the website, run this script, then release the Software change.
// The dumps show bowler names. Do not commit this script with its output.

/// <summary>
/// Set to true to write to Registrations. False is a dry run (validate + dump only).
/// </summary>
const bool Commit = false;

/// <summary>
/// Duplicate check-ins to leave out, by Software id. Filled in by the product owner from the dry run.
/// </summary>
static readonly HashSet<int> SkippedCheckIns = [];

async Task Main()
{
	(Commit ? "COMMIT - registrations will be written." : "DRY RUN - nothing will be written.").Dump("Mode");

	var squads = Squads.Where(s => s.LegacyId != null).ToDictionary(s => s.LegacyId!.Value, s => s.DomainId);
	var bowlers = Bowlers.Where(b => b.LegacyId != null).ToDictionary(b => b.LegacyId!.Value, b => b.DomainId);
	var memberships = BowlerMemberships.Where(m => m.LegacyId != null).ToDictionary(m => m.LegacyId!.Value, m => m.DomainId);

	var existing = Registrations.Select(r => new { r.LegacyId, r.SquadId, r.BowlerId }).ToList();
	var loadedIds = existing.Where(r => r.LegacyId != null).Select(r => r.LegacyId!.Value).ToHashSet();
	var takenPlaces = existing.Select(r => (r.SquadId, r.BowlerId)).ToHashSet();

	var checkIns = await GetCheckInsAsync();

	var alreadyLoaded = new List<CheckIn>();
	var skippedByOwner = new List<CheckIn>();
	var noSquad = new List<CheckIn>();
	var noBowler = new List<CheckIn>();
	var candidates = new List<Mapped>();

	foreach (var row in checkIns)
	{
		if (loadedIds.Contains(row.Id))
		{
			alreadyLoaded.Add(row);
		}
		else if (SkippedCheckIns.Contains(row.Id))
		{
			skippedByOwner.Add(row);
		}
		else if (!squads.TryGetValue(row.SquadId, out var squadId))
		{
			noSquad.Add(row);
		}
		else if (!bowlers.TryGetValue(row.BowlerId, out var bowlerId))
		{
			noBowler.Add(row);
		}
		else
		{
			var membershipId = row.MembershipId is { } id ? memberships.GetValueOrDefault(id) : null;
			candidates.Add(new Mapped(row, squadId, bowlerId, ReadLane(row.Assignment), membershipId));
		}
	}

	// Two check-ins for one place, or one whose place the website already filled from another check-in.
	var duplicates = candidates
		.GroupBy(m => (m.SquadId, m.BowlerId))
		.Where(g => g.Count() > 1 || takenPlaces.Contains(g.Key))
		.SelectMany(g => g)
		.ToList();

	var toInsert = candidates.Except(duplicates).ToList();

	new
	{
		CheckIns = checkIns.Count,
		ToInsert = toInsert.Count,
		AlreadyLoaded = alreadyLoaded.Count,
		SkippedByOwner = skippedByOwner.Count,
		NoSquad = noSquad.Count,
		NoBowler = noBowler.Count,
		Duplicates = duplicates.Count,
		Reconciles = checkIns.Count == toInsert.Count + alreadyLoaded.Count + skippedByOwner.Count
			+ noSquad.Count + noBowler.Count + duplicates.Count,

		Paid = toInsert.Count(m => m.Row.Paid),
		Reserved = toInsert.Count(m => !m.Row.Paid),
		ReservedInCompletedTournaments = toInsert.Count(m => !m.Row.Paid && m.Row.TournamentCompleted),
		LinkedToMembership = toInsert.Count(m => m.MembershipId is not null),
		MembershipNotOnWebsite = toInsert.Count(m => m.Row.MembershipId is not null && m.MembershipId is null),
		UnreadableLane = toInsert.Count(m => m.Lane is null)
	}.Dump("Summary");

	duplicates.Select(m => m.Row).OrderBy(r => r.SquadId).ThenBy(r => r.BowlerId)
		.Dump("Duplicates: same bowler, same squad. List the ones to leave out in SkippedCheckIns");

	noSquad.GroupBy(r => new { r.TournamentId, r.TournamentName, r.SquadId })
		.Select(g => new { g.Key.TournamentId, g.Key.TournamentName, g.Key.SquadId, CheckIns = g.Count() })
		.Dump("Squads not on the website");

	noBowler.Dump("Bowlers not on the website");
	toInsert.Where(m => m.Lane is null).Select(m => m.Row).Dump("Lanes that could not be read (loaded with no lane)");
	toInsert.Where(m => m.Row.MembershipId is not null && m.MembershipId is null).Select(m => m.Row)
		.Dump("Memberships not on the website (loaded with no link)");
	toInsert.Where(m => !m.Row.Paid && m.Row.TournamentCompleted).Select(m => m.Row)
		.Dump("Unpaid check-ins in completed tournaments");

	// This is each finished tournament's entry count on the 1099 Pay page.
	toInsert.Where(m => m.Row.Paid)
		.GroupBy(m => new { m.Row.TournamentId, m.Row.TournamentName })
		.Select(g => new { g.Key.TournamentId, g.Key.TournamentName, PaidBowlers = g.Count() })
		.OrderByDescending(x => x.TournamentId)
		.Dump("Paid bowlers by tournament", 1);

	toInsert.TakeLast(25).Dump("Most recent rows to insert", 1);

	if (!Commit)
	{
		return;
	}

	if (duplicates.Count > 0)
	{
		throw new InvalidOperationException($"{duplicates.Count} check-ins share a place. Add the ones to leave out to SkippedCheckIns.");
	}

	Registrations.AddRange(toInsert.Select(m => new Registrations
	{
		DomainId = Guid.AsDomainId(),
		SquadId = m.SquadId,
		BowlerId = m.BowlerId,
		Status = m.Row.Paid ? 1 : 0,
		LaneNumber = m.Lane?.Number,
		SpotLetter = m.Lane?.Letter,
		BowlerMembershipId = m.MembershipId,
		LegacyId = m.Row.Id
	}));

	await SaveChangesAsync();

	new { Inserted = toInsert.Count, TotalOnWebsite = Registrations.Count() }.Dump("Write result");
}

record CheckIn(
	int Id, int BowlerId, string BowlerName, int SquadId, int? TournamentId, string? TournamentName,
	bool TournamentCompleted, bool Paid, string? Assignment, int? MembershipId);

record Lane(short Number, string Letter);

record Mapped(CheckIn Row, string SquadId, string BowlerId, Lane? Lane, string? MembershipId);

static readonly Regex LanePattern = new(@"\A(?<lane>[0-9]{1,2})(?<spot>[A-Za-z]{1,2})\z");

static Lane? ReadLane(string? assignment)
{
	var match = LanePattern.Match(assignment?.Trim() ?? "");

	return match.Success && short.Parse(match.Groups["lane"].Value) is > 0 and var number
		? new Lane(number, match.Groups["spot"].Value.ToUpperInvariant())
		: null;
}

async Task<List<CheckIn>> GetCheckInsAsync()
{
	var table = await QuerySoftwareDatabaseAsync("""
		select c.Id, c.BowlerId, concat(b.FirstName, ' ', b.LastName) as BowlerName, c.SquadId,
			t.Id as TournamentId, t.Name as TournamentName, cast(isnull(t.Completed, 0) as bit) as TournamentCompleted,
			c.Paid, c.Assignment, c.MembershipDue_Id
		from dbo.CheckIns c
		join dbo.Bowlers b on b.Id = c.BowlerId
		left join (
			select Id, TournamentId from dbo.Squads_SinglesSquad
			union all
			select Id, TournamentId from dbo.Squads_TeamSquad
		) s on s.Id = c.SquadId
		left join dbo.Tournaments t on t.Id = s.TournamentId
		order by c.Id
		""");

	return [.. table.AsEnumerable().Select(r => new CheckIn(
		r.Field<int>("Id"),
		r.Field<int>("BowlerId"),
		r.Field<string>("BowlerName")!,
		r.Field<int>("SquadId"),
		r.Field<int?>("TournamentId"),
		r.Field<string>("TournamentName"),
		r.Field<bool>("TournamentCompleted"),
		r.Field<bool>("Paid"),
		r.Field<string>("Assignment"),
		r.Field<int?>("MembershipDue_Id")))];
}
```

Then copy two blocks unchanged from `v1.2.0- Bowler Membership Port.linq`: `IdExtensions` (`Guid.AsDomainId()`), and `QuerySoftwareDatabaseAsync` with `QueryDatabaseAsync`.

LINQPad names its classes from the live table, so check `Registrations`' property names and types once the migration has run locally.

### Tests

New factories in `tests/Neba.TestFactory/Tournaments/`:

```csharp
public static class LaneAssignmentFactory
{
    public const short ValidLaneNumber = 12;
    public const string ValidSpotLetter = "A";

    public static LaneAssignment Create(short? laneNumber = null, string? spotLetter = null);
    public static IReadOnlyCollection<LaneAssignment> Bogus(int count, int? seed = null);
}

public static class RegistrationFactory
{
    public const int ValidLegacyId = 1;

    // Through Registration.CreateFromLegacy. Defaults: Paid, lane 12A, no membership.
    // The squad and bowler must exist before the registration is saved, as with SquadScoreFactory.
    public static Registration Create(
        SquadId? squadId = null,
        BowlerId? bowlerId = null,
        RegistrationStatus? status = null,
        LaneAssignment? laneAssignment = null,
        BowlerMembershipId? bowlerMembershipId = null,
        int? legacyId = null);
    public static IReadOnlyCollection<Registration> Bogus(int count, int? seed = null);
}
```

| File (under `tests/Neba.Api.Tests/`) | Covers |
| --- | --- |
| `Features/Tournaments/Domain/LaneAssignmentTests` (unit) | Valid lanes; letter trimmed and capitalized; lane 0 and 100, no letter, three letters and a digit refused; `ToString` |
| `Features/Tournaments/Domain/RegistrationTests` (unit) | Create copies every value; legacy ID 0 refused; update returns true for each changed field and false when all match |
| `Legacy/Registrations/LegacyRegistrationMappingTests` (unit) | Paid and unpaid; `12A`, `12AA`, ` 7b `, blank, null, `A12`, `0A`, `100A` |
| `Legacy/Registrations/RegistrationEndpointTests` | Validators; each route returns 202 and queues the right job; ID 0 returns 400; missing API key refused |
| `Database/Configurations/RegistrationConfigurationTests` (integration) | Saves with and without a lane; second registration for one bowler and squad refused; second `LegacyId` refused, two nulls allowed; deleting a membership clears the link |
| `Legacy/Registrations/RegistrationSyncJobTests` (integration) | See below |
| `Legacy/Sync/RegistrationWeeklySyncJobTests` (integration) | Changed, missing and extra IDs queue the right job; an unpaid extra in a completed tournament stays, and in an open one is deleted; a known duplicate is not queued; a check-in moved to another bowler is queued with an old timestamp; check-ins with no squad on the website are not queued, and only recently changed ones alert; both limits alert and queue nothing for that list; an empty Software alerts and queues nothing |

`RegistrationSyncJobTests` covers:

- Add, pay, change lane, delete. The same call twice changes nothing.
- Update after the row is gone keeps the registration. Delete while the row is still there updates it.
- Each row of the Deletes table, including a membership with no `LegacyId`, which is never deleted.
- A bowler removed and added again, with the calls in either order.
- A duplicate keeps the first and alerts. Deleting the kept check-in queues the other one. A place held by a registration made on the website is kept and alerts.
- An unknown squad alerts once for two check-ins.
- A new bowler is created, the bowler cache is cleared and the SSN job is queued. A bowler that cannot be created alerts once for two check-ins.
- A check-in moved to another bowler.
- A membership not on the website yet leaves no link; the next run adds it.
- An unreadable lane saves with none.
- A lock that cannot be taken throws.

Existing tests to change:

- `BowlerMembershipSyncJobTests`: add a `CheckIns` table to its schema. New cases: creating a membership queues the update for its check-in; deleting one queues the delete for the linked check-in; neither queues anything when there is no check-in.
- Every file that calls `MapLegacyGroup()` must register the three new validators, or its whole group fails. Find them with `grep -rl MapLegacyGroup tests`.
- `AuditClassificationInventoryTests`: its snapshot gains the `Registration` lines in commit 4 and loses the two paid entry count lines in commit 10.
- `BowlerForeignKeyInventoryTests`: its snapshot gains `registrations.bowler_id (Registration)`. The test asks that a bowler merge handle each new key; no merge exists on the website yet, so only the snapshot changes.
- `WeeklyLegacySyncTests`: a case for the new entry's 45-minute delay.
- Pay count: `TaxPayEntryCountReaderTests` and `GetTaxPayEntryCountQueryHandlerTests` seed registrations through `TaxPaySeed`, one paid registration per bowler in each squad. Its `paidEntryCount` parameter stays until commit 10, because a test deleted there still passes it. Commit 10 drops it and gives the seeded results time its own constant in place of `TournamentFactory.ValidPaidEntryCountCopiedAt`. Cases: only paid ones count; 20 Baker teams (100 paid bowlers) count 100, and a doubles team counts 2; one bowler in two squads counts twice; Cancelled is left out and Scheduled counts 0.
- Pay count, smaller edits: `TaxPayCountRulesTests`, `ContractValuesTests`, `CompleteTournamentSyncJobTests`, the five `TaxPay*Factory` files, `TournamentFactory`, and in the website tests `TaxPayHost`, `TaxPayDisplayTests` and `TaxPayEntryCountTests`.
- Deleted: `SyncPaidEntryCountTests`, `TournamentPaidEntryCountTests`, `TournamentPaidEntryCountConfigurationTests`.
- Two searches find what is left. After commit 9 the first still finds the `PaidEntryCount` code that commit 10 removes. After commit 10 both must find nothing. Old migrations keep the names and are left out.

  ```bash
  grep -rniE "PaidEntryCount|softwareCheckIns|countMissing" src tests --include='*.cs' --include='*.ts' --include='*.razor' --include='*.txt' --exclude-dir=Migrations --exclude-dir=bin --exclude-dir=obj
  grep -rnE "TaxPayEntrySource(Values)?\.SquadScores|squadScores" src/Neba.Api/Features/TaxReporting src/Neba.Api.Contracts/TaxReporting src/Neba.Website.Server/Management/TaxReporting tests/Neba.TestFactory/TaxReporting tests/Neba.Api.Tests/Features/TaxReporting tests/Neba.Website.Tests/Management/TaxReporting tests/e2e/mock-api/mock-tax-pay.ts
  ```
- e2e: in `tests/e2e/mock-api/mock-tax-pay.ts` every source becomes `registrations`, and the `MOCK_PAY_NO_COUNT` tournament and its `countMissing` gap go, with the spec steps that use them.

### Docs

- `docs/ubiquitous-language.md`: add Registration, Registration Status, Reservation and Lane Assignment. Paid Entry Count keeps its definition (one bowler in one squad, so a doubles team is two and a Baker team is five), its source becomes paid registrations, and its Baker rule goes. The provisional count entry loses "Count missing".
- `docs/help/1099-pay.md`: line 61 becomes "**One entry is one paid bowler in one squad.** A doubles team is two entries and a Baker team is five. A bowler who paid for two squads is two. This differs from the tournament page, which counts teams." The sources table becomes one sentence: "The number comes from the tournament's paid registrations." "Entry count missing" and "or is missing its Baker count" go. Refresh `images/1099-pay/pay.png` if its count list is in view.
- `docs/plans/registration.md`: a note on what this plan supersedes, and the spot letter.
- `docs/design/tournament-portal/README.md`: close Q-46 and record these decisions.
- `docs/api/software-backdoor-plan.md`, removal list: add `Registration.CreateFromLegacy`, `Registration.UpdateFromLegacy` and the `legacy_id` column on `registrations`; under "Replace first", add that registrations arrive only through `/legacy`. Take off the paid entry count items.
- `CLAUDE.md`, "Software data migration": add registrations to "Migrated so far" (the 1099 pay count reads them).
- `docs/learnings/backend.md`, "1099-NEC pay": the bullet on the two paid entry count columns becomes: the entry count is paid registrations, one per bowler per squad, never divided by team size.
- `docs/go-live/v1.6.0.md`:

```markdown
## Registrations from the management software (#309)

- [ ] Before the deploy: write down each tournament's entry count for the open tax year from the 1099 Pay page. The deploy removes
      the stored Baker counts, so they cannot be read afterward.
- [ ] After the deploy: run `data-migration/v1.6.0- Registration Port.linq` as a dry run. Decide every duplicate, check that
      Reconciles is true, and note the NoSquad and NoBowler totals: those check-ins do not load. Then set `Commit = true` and run it once. The 1099 Pay page shows zero entries for past
      tournaments until this is done.
- [ ] After the script: compare each tournament's entry count with the one written down, and explain every difference.
- [ ] Then release the management software change. Before that, no new check-in reaches the website.
- [ ] After that release: run the script again, with the same IDs in `SkippedCheckIns`. It loads check-ins added in between. It
      does not update or delete, so also use "send registrations again" for each squad still open. Monday's sync corrects the rest.
- [ ] Check one live squad: add a reservation, pay it, move the lane and delete it, and see each on the website's table.
- [ ] Tell staff to leave a no-show's reservation in the management software, and to delete one only when the bowler cancels.
- [ ] Tell whoever enters 1099 pay that entries now come from paid registrations. A count may change a little, and saved
      amounts may then ask to be saved again.
```

### Not checked

- The live Software database was not read. The plan relies on its schema script for the delete rule between memberships and check-ins, and for the table and column names.
- Whether past data holds duplicates or unreadable lanes. The dry run answers both.
- That EF creates both lane columns as nullable, and that `MembershipDue_Id` maps to the record through its alias. The first integration tests show both.

### Not in this phase

Pages, public or staff endpoints, live updates, teams and forfeits, no-shows and fines (#374, #321), money fields (#318, #319), and checking in or assigning lanes on the website.

## Phase 2: UI

*Approved 2026-12-23.*

No new page, route, form or permission. Only text on the 1099 Pay page's entry count panel (`TaxPayEntryCountPanel.razor`) changes, so there are no mockups.

| On the panel | Today | After |
| --- | --- | --- |
| Under each tournament's name | "Singles, Squad scores" or "Baker, Software check-ins (paid)" | "Singles, Paid registrations" |
| A Baker with no copied count | A dash, and "Entry count missing" | Cannot happen: it shows its number, as any tournament does |
| The "Count not final" notice | Not finished, no results, or entry count missing | Not finished, or no results |

- **`TaxPayDisplay.cs`**: the only website file to edit. Its code is under Phase 1, "Entry count for the 1099-NEC pay page", because removing the API's old values breaks the website build until it changes. Both ship in one commit.
- **bUnit**: `TaxPayDisplayTests` and `TaxPayEntryCountTests` lose the old sources and the missing count, and gain "Paid registrations".
- **Playwright**: no new spec. `TaxPay.spec.ts` drops its check for the Baker with no count, and `mock-tax-pay.ts` changes as listed under Tests.

## Prompt for the Software (nebamgmt-v3)

*Paste it into a new session opened in the `nebamgmt-v3` repository. It does not need this plan.*

````markdown
Send every check-in change to the NEBA website, so its registrations stay current.

## Background

The website now keeps its own copy of the `CheckIns` table, called registrations. It reads each row from our database, so we
send only the row's ID, after the save. We already do this for bowlers and memberships through
`Common/NEBA.Common/Adapters/WebsiteSyncAdapter.cs`. Follow that pattern.

| Route (POST, `X-Api-Key` header) | Body | Send when |
| --- | --- | --- |
| `/legacy/registrations/new` | `{"checkInId":123}` | A check-in or reservation is added |
| `/legacy/registrations/update` | `{"checkInId":123}` | A reservation is paid, or a lane changes |
| `/legacy/registrations/delete` | `{"checkInId":123}` | A check-in or reservation is deleted |

The website answers 202 and does the work later. Calls may arrive in any order and more than once. An unpaid row
(`Paid = 0`) is a reservation; it uses the same calls.

## 1. WebsiteSyncAdapter

Add `NotifyNewRegistration(int checkInId)`, `NotifyRegistrationUpdated(int checkInId)` and
`NotifyRegistrationDeleted(int checkInId)`. Model them on `NotifyNewBowlerMembership` and its private helper
`NotifyBowlerMembership(jobName, relativeUrl, id)`: the helper catches everything, because the save has already
succeeded and a failed call must never look like a failed save.

Add `Task<SyncResult> NotifyRegistrationUpdatedAsync(int checkInId)` through `SendConfiguredAsync`, for step 3.

If several calls fail, staff see only the last notice, because `ShowSyncToast` in `Main/NEBA.UI/Main.cs` reuses one panel. Leave
that as it is: `C:\neba\website-sync.log` lists every failure, and step 3 resends the squad.

## 2. Data/NEBA.Data/Repositories/Tournaments/CheckInRepository.cs

Every call goes after `Commit()`.

- `Add(IEnumerable<(checkIn, membership, debit)>)`: one call per check-in. In the private `Add`, a check-in with `Id == 0`
  is new and gets its real ID only at the commit, so collect the entities the way `_newMemberships` does. Any other is a
  reservation being paid: collect its ID and send an update. Clear both lists at the start, as `_newMemberships` is, so a
  failed save leaves nothing behind. Keep the order: bowlers, memberships, then registrations.
- `Add(int squadId, Bowler bowler, string laneAssignment)`: this adds a reservation. Send new, after `NotifyNewBowlers()`.
- `ChangeLaneAssignment`: send update.
- `Delete`: send delete for the check-in. Keep the existing membership call.

Do not add calls here:

- `TournamentRepository.Completed` deletes the tournament's unpaid check-ins. **Send nothing for them.** The website keeps
  those reservations on purpose, to see who reserved and never came. A delete call would erase the only record.
- `BowlerMembershipRepository.Delete` already tells the website, and the website checks the linked check-in itself.
- The lane lock methods. A lock is not a lane change.

- `Scripts/Merge Bowler.sql` moves check-ins with raw SQL. Leave it; the website's weekly sync corrects those.

Search for any other code that adds, changes or removes `CheckIns` rows, and tell me what you find before you add a call for it.

## 3. "Send registrations again" in the Jobs menu

Add an item for the current squad next to the Squad Scores Synced one, with the same permission
(`FunctionCodes.RetriggerWebsiteSyncJob`) and the same confirmation. Follow `RetriggerSquadScoresSynced` through each layer:

- `Tournaments/NEBA.Tournaments.BusinessLogic/`: a class like `Scores/RetriggerSquadScoresSyncedBO.cs`. It reads the squad's
  check-ins with the check-in repository's `Retrieve(squadId)` and awaits `NotifyRegistrationUpdatedAsync` for each, one at a
  time. Stop at the first failure and return that `SyncResult`. With no check-ins, set an error as the scores one does.
  Add the new file to the `.csproj` (`<Compile Include=...>`): these projects list every file.
- `NEBA.Tournaments.UI.Presenters`: `TournamentPortalPresenter`, `Singles/SinglesTournamentPortalPresenter`,
  `Team/TeamTournamentPortalPresenter`.
- `NEBA.Tournaments.UI`: `TournamentPortal` and its designer file, `Singles/SinglesTournamentPortal`, `Team/TeamTournamentPortal`.

It sends updates only, so it adds and corrects registrations but never deletes one.

## 4. Check before you finish

- Add tests in the style the repository already uses. If `CheckInRepository` cannot be tested without a database, say so.
- Try by hand: add a check-in, add a reservation, pay it, change a lane, delete one with and without its membership, check in a
  new bowler with a new membership, and complete a tournament that has an unpaid reservation (no delete call).
  `C:\neba\website-sync.log` shows each call.

## Release order

Release this only after the website has the three routes and its one-time import has run. Before that the calls fail with 404
and staff see error notices.
````

## Commit plan

*Approved 2026-12-23.*

Do these in order. Each builds and passes its own tests. Stage files by name, never `git add -A`. The code for each is in Phase 1 under the heading named.

- **1. Plan registrations from the management software**
  This plan.
  - `docs/plans/registrations-from-software.md`

- **2. Make feature plans review the Software when it is involved**
  Not part of the feature. Kept on its own so it can be reviewed or dropped alone.
  - `.claude/skills/feature-plan/SKILL.md`

- **3. Add the Registration domain model** (Domain)
  The record and its rules, before anything stores or syncs it.
  - `src/Neba.Api/Features/Tournaments/Domain/`: `RegistrationId.cs`, `RegistrationStatus.cs`, `LaneAssignment.cs`, `RegistrationErrors.cs`, `Registration.cs`
  - `tests/Neba.TestFactory/Tournaments/`: `LaneAssignmentFactory.cs`, `RegistrationFactory.cs`
  - `tests/Neba.Api.Tests/Features/Tournaments/Domain/`: `LaneAssignmentTests.cs`, `RegistrationTests.cs`

- **4. Store registrations** (Database)
  The table alone, so the migration can be reviewed by itself.
  - `src/Neba.Api/Database/Configurations/RegistrationConfiguration.cs`, `src/Neba.Api/Database/AppDbContext.cs`, `src/Neba.Api/Auditing/AuditingConfiguration.cs`
  - Migration `AddRegistrations` and the model snapshot
  - `tests/Neba.Api.Tests/Database/Configurations/RegistrationConfigurationTests.cs`, and the `BowlerForeignKeyInventoryTests` and `AuditClassificationInventoryTests` snapshots

- **5. Sync a check-in from the Software to a registration** (Legacy sync)
  The job comes before anything that queues it.
  - `src/Neba.Api/Legacy/Registrations/`: `LegacyRegistrationMapping.cs`, `RegistrationSyncJob.cs`
  - `tests/Neba.Api.Tests/Legacy/Registrations/`: `LegacyRegistrationMappingTests.cs`, `RegistrationSyncJobTests.cs`

- **6. Link registrations to memberships as either one arrives or goes** (Legacy sync)
  A membership can reach the website after its check-in, and the Software can delete a check-in with its membership and send no call for it.
  - `src/Neba.Api/Legacy/BowlerMemberships/BowlerMembershipSyncJob.cs`
  - `tests/Neba.Api.Tests/Legacy/BowlerMemberships/BowlerMembershipTests.cs`

- **7. Accept registration calls from the Software** (Legacy sync)
  Opens the three routes, now that the job behind them works.
  - `src/Neba.Api/Legacy/Registrations/`: `NewRegistration.cs`, `UpdateRegistration.cs`, `DeleteRegistration.cs`
  - `src/Neba.Api/Legacy/LegacyEndpoints.cs`, `src/Neba.Api/Legacy/LegacyConfiguration.cs`
  - `tests/Neba.Api.Tests/Legacy/Registrations/RegistrationEndpointTests.cs`
  - Every test file that calls `MapLegacyGroup()`: they must register the new validators in this commit, or they all fail. There are 12 (`HealthTests.cs` only names it in a comment).

- **8. Catch missed registration calls in the weekly sync** (Legacy sync)
  A call that never arrives would otherwise stay missing.
  - `src/Neba.Api/Legacy/Sync/`: `RegistrationWeeklySyncJob.cs`, `WeeklyLegacySync.cs`
  - `tests/Neba.Api.Tests/Legacy/Sync/`: `RegistrationWeeklySyncJobTests.cs`, `WeeklyLegacySyncTests.cs`

- **9. Count 1099 pay entries from paid registrations** (Entry count; Phase 2)
  One source for every format. The API, contract and website change together because the shared values are removed.
  - `src/Neba.Api/Features/TaxReporting/`: `TaxPayEntryCountReader.cs`; `Domain/` `TaxPayEntrySource.cs`, `TaxPayCountGap.cs`, `TaxPayCountRules.cs`, `TaxPayTournamentFacts.cs`; `GetTaxPayEntryCount/` `GetTaxPayEntryCountSummary.cs`, `TaxPayTournamentEntryDto.cs`
  - `src/Neba.Api.Contracts/TaxReporting/`: `TaxPayEntrySourceValues.cs`, `TaxPayCountGapValues.cs`, `GetTaxPayEntryCount/TaxPayTournamentEntryResponse.cs`
  - `src/Neba.Website.Server/Management/TaxReporting/Pay/TaxPayDisplay.cs`
  - `tests/Neba.TestFactory/TaxReporting/`: `TaxPayEntryCountDtoFactory.cs`, `TaxPayEntryCountResponseFactory.cs`, `TaxPayTournamentEntryDtoFactory.cs`, `TaxPayTournamentEntryResponseFactory.cs`, `TaxPayTournamentFactsFactory.cs`
  - `tests/Neba.Api.Tests/Features/TaxReporting/`: `TaxPaySeed.cs`, `TaxPayEntryCountReaderTests.cs`; `Domain/` `ContractValuesTests.cs`, `TaxPayCountRulesTests.cs`; `GetTaxPayEntryCount/` `GetTaxPayEntryCountQueryHandlerTests.cs` and the `GetTaxPayEntryCountEndpointTests` snapshot
  - `tests/Neba.Website.Tests/Management/TaxReporting/Pay/`: `TaxPayHost.cs`, `TaxPayDisplayTests.cs`, `TaxPayEntryCountTests.cs`
  - `tests/e2e/mock-api/mock-tax-pay.ts`, `tests/e2e/TaxPay.spec.ts`

- **10. Remove the Baker entry count copied from the Software** (Entry count; Database)
  Nothing reads it after commit 9.
  - Delete from `src/Neba.Api/Legacy/Tournaments/Complete/`: `SyncPaidEntryCountJob.cs`, `SyncPaidEntryCountEndpoint.cs`, `SyncPaidEntryCountJobLogMessages.cs`
  - `src/Neba.Api/Legacy/LegacyEndpoints.cs`, `src/Neba.Api/Legacy/Tournaments/Complete/CompleteTournamentSyncJob.cs`
  - `src/Neba.Api/Features/Tournaments/Domain/`: `Tournament.cs`, `TournamentErrors.cs`
  - `src/Neba.Api/Database/Configurations/TournamentConfiguration.cs`, migration `DropTournamentPaidEntryCount` and the model snapshot
  - `tests/Neba.TestFactory/Tournaments/TournamentFactory.cs`, `tests/Neba.Api.Tests/Features/TaxReporting/TaxPaySeed.cs`, the `AuditClassificationInventoryTests` snapshot, `tests/Neba.Api.Tests/Database/Migrations/AddTaxPayMigrationTests.cs`, `tests/Neba.Api.Tests/Legacy/Tournaments/Complete/CompleteTournamentSyncJobTests.cs`
  - Delete `TournamentPaidEntryCountConfigurationTests.cs`, `TournamentPaidEntryCountTests.cs`, `SyncPaidEntryCountTests.cs`

- **11. Add the registration port script** (Port script)
  Loads past check-ins once at release. LINQPad runs it, not the build, so check its property names against the local table by hand. Commit it with `Commit = false`, no IDs in `SkippedCheckIns` and no output.
  - `data-migration/v1.6.0- Registration Port.linq`

- **12. Document registrations and the new entry count** (Docs)
  - `docs/ubiquitous-language.md`, `docs/help/1099-pay.md` (and every picture in `docs/help/images/1099-pay/`, since each shows the count list), `docs/plans/registration.md`, `docs/design/tournament-portal/README.md`, `docs/api/software-backdoor-plan.md`, `docs/learnings/backend.md`, `docs/go-live/v1.6.0.md`, `CLAUDE.md`

- **13. Run dotnet format**
  Run `dotnet format` at the repo root and commit the files it changed, by name. If it changed nothing, commit only this plan with the box ticked.

Run the full test suite once, after commit 13. The Software change is not in this list: it is made in `nebamgmt-v3` from the prompt above.
