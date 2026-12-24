# Fines

Staff give bowlers fines at a tournament, record when they are paid, and see who still owes. The list of fines is kept in the Management Portal. Ticket: #321. The tournament financial report (#318) and the Complete Tournament page (#374) build on this.

## Implementing this plan

This file is about 4,500 lines. **Do not read it all.** Read, in this order:

1. This section.
2. "Decisions locked in during scoping", with its page flow.
3. "Not checked" in each phase.
4. "Commit plan".
5. Only the sections the current commit needs (map below).

**When two parts disagree:** decisions, then this section and "Not checked", then the code drafts, then #321 and the other docs. Where the repo's names differ from the plan's, the repo wins: fix the plan when you find one.

**State of the drafts.** Nothing has been compiled or run. The mockups were opened in a browser; no Blazor page was. The riskiest existing names were checked against the repo on 2026-12-24. The drafts show each file's final form, so these cannot be copied whole in one commit:

- `IFinesApi` grows with commits 7 to 10. Add only the methods whose endpoints the commit builds. The same goes for the "Contracts" section.
- `FinesPage.razor` shows the **List of fines** link in its header. Leave it out of commit 14; commit 15 adds it.
- `TournamentAreas.Fines` is defined in commit 14 but joins `TournamentAreaCatalog` only in commit 18.

**Branch.** `321-feature-tournament-portal-fines`, off `release/v1.6.0`. Before commit 2, and again before opening the pull request, look at the base branch for #367 (lane assignments). It has the same squads endpoint and touches `Permission.cs`, `SecurityRoleSeeder.cs`, `TournamentAreaCatalog.cs`, `SampleAreas.cs` and `mock-api-server.ts`. If it is in, use its versions and skip commit 2.

**For each commit:**

1. Read its entry and its sections.
2. Make the changes in this session.
3. Run `dotnet build`, then the tests below, once. Show failures, not whole logs.
4. Fix failures. Update the plan if the code moved away from it.
5. Stage the files by name, commit with the entry's subject and the session's attribution lines, and tick the box. The tick goes in the next commit.

| Commits | Tests (integration tests need Docker) |
| --- | --- |
| 1 | None |
| 2 | `dotnet test --project tests/Neba.Api.Tests --filter-class "*ListSquads*"` |
| 3, 7, 8, 9, 10 | `dotnet test --project tests/Neba.Api.Tests --filter-class "*Fine*" --filter-class "*.Architecture.*"` |
| 4 | As 3, with `--filter-class "*InventoryTests"` |
| 5 | `dotnet test --project tests/Neba.Api.Tests --filter-class "*DeleteTournament*"` |
| 6 | `dotnet test --project tests/Neba.Api.Tests --filter-class "*SecurityRoleSeederTests"`, then `dotnet test --project tests/Neba.Website.Tests` |
| 11, 13, 16, 17 | `dotnet test --project tests/Neba.Website.Tests` |
| 12 | `npm run test:e2e -- tests/e2e/ManagementPortalHome.spec.ts` |
| 14 | `dotnet test --project tests/Neba.Website.Tests`, then `npm run test:e2e -- tests/e2e/ManagementFines.spec.ts tests/e2e/ManagementPortalHome.spec.ts tests/e2e/ManagementPortal.spec.ts` |
| 15 | `dotnet test --project tests/Neba.Website.Tests`, then `npm run test:e2e -- tests/e2e/ManagementFines.spec.ts` |
| 18 | `dotnet test --project tests/Neba.Website.Tests`, then `npm run test:e2e -- tests/e2e/TournamentFines.spec.ts tests/e2e/ManagementFines.spec.ts tests/e2e/TournamentPortal.spec.ts` |
| 19 | `npm run docs:screenshots -- fines` with the stack running |
| 20 | `dotnet test` and `npm run test:e2e`, both in full |

A filter that matches no test exits with an error, so check the count it reports.

**Do not:**

- Spawn subagents.
- Put fines behind a feature flag, or cache any fines query.
- Change `nebamgmt-v3`, or send it anything about fines.
- Add search, paging or a record page to the list of fines.
- Resend a save on your own, in code or in a dialog. The same fine can be given twice.
- Build the financial report (#318), the Complete Tournament page (#374), or anything that stops a bowler who owes from entering.
- Build `tournament-fines-2.html`.
- Log a bowler's name, a note or a waive reason.
- Push or open a pull request unless asked.

**Before and during specific commits**

| Commit | Check |
| --- | --- |
| 4 | Read the generated migration. Reorder its columns by hand, and check that it adds no real column for `xmin`. |
| 7 | How `UniqueConstraintException` arrives for an index EF does not know about. |
| 8 | That EF translates `Version` and `StartDate.Year` in the projections. |
| 13 | That `NebaDateInput` works outside an `EditForm`. If not, wrap the field in `MarkFinePaidModal` in one. |
| 14, 15, 18 | Open the page beside its mockup at 1280 and 390 pixels, and click through every dialog. |
| 18 | On a phone width, how **Give a fine** feels when it opens with the list of bowlers down. |
| 19 | Screenshots use sample names only. |

One local Aspire stack runs at a time. If #367 is being built in another folder, stop its stack before starting this one.

**Commit to section map.** "P1" is under "Phase 1: API", "P2" under "Phase 2: UI".

| Commit | Sections |
| --- | --- |
| 1 | None |
| 2 | P1 "Tournament squads (shared with #367)" |
| 3 | P1 "Domain", the factories in "Tests", the glossary line in "Docs" |
| 4 | P1 "Database", the audit line in "Permissions and existing code", "Tests" |
| 5, 6 | P1 "Permissions and existing code", "Tests", "Docs" |
| 7 | P1 "Shared pieces", "Contracts", and in "Endpoints and handlers": the table, the endpoint shape, `ListFineTemplates`, "Commands for the list of fines", "Validators" |
| 8 | P1 "Shared pieces", "Contracts", and in "Endpoints and handlers": the table, "Queries", "Validators" |
| 9, 10 | P1 "Shared pieces", "Contracts", and in "Endpoints and handlers": the table, the endpoint shape, "Commands for bowler fines", "Validators" |
| 11 | P2 "Existing files to change" |
| 12 | P1 "Contracts", P2 "Tests" (Playwright) |
| 13 | P2 "Shared pieces", "Unsaved input and failed saves", "Mockups" |
| 14, 15 | P2 "Management Portal", "Existing files to change", "Mockups" |
| 16, 17 | P2 "Tournament Portal", "Mockups" |
| 18 | P2 "Tournament Portal", "Existing files to change", "Mockups" |
| 19 | P2 "Docs" |

Tests for any commit: "Tests" in its phase.

**Mockups** are in `docs/plans/mockups/fines/`. Build from `tournament-fines-1.html` (commits 16 to 18), `management-fines.html` (14) and `fine-list.html` (15). The dialogs are in all of them. The site does not turn dark mode on, so there is no dark version to match.

**Progress**

- [x] 1. Add the fines plan and mockups
- [x] 2. List a tournament's squads
- [x] 3. Add fines to the domain
- [x] 4. Store fines and the starting list
- [x] 5. Refuse to delete a tournament that has fines
- [x] 6. Add the fines permissions
- [x] 7. Let staff change the list of fines through the API
- [x] 8. List bowler fines through the API
- [x] 9. Give, change, waive and delete a fine through the API
- [x] 10. Record and undo a fine's payment through the API
- [x] 11. Connect the website to the fines API
- [x] 12. Answer the fines routes in the e2e mock API
- [x] 13. Add the parts the fines pages share
- [x] 14. Add the Fines page to the Management Portal
- [x] 15. Add the List of Fines page
- [x] 16. Work out what a tournament's fines page shows
- [x] 17. Add the dialogs to give, change and waive a fine
- [x] 18. Replace the sample Fines page in the Tournament Portal
- [x] 19. Write the help pages for fines
- [ ] 20. Run dotnet format

## Decisions locked in during scoping

All made 2026-12-24 by the product owner unless marked otherwise.

**Words**
- **Fine template**: an entry in the list of fines (name, description, default amount). Code: `FineTemplate`. Staff pages call it "the list of fines".
- **Bowler fine**: one fine given to one bowler. Code: `BowlerFine`.

**Scope**
- Staff can edit the list of fines, on one small page: a short table, with add and edit in a modal. No search, no paging, no record page. A fixed list was considered and dropped, because each new fine or changed default would wait for a release.
- No feature flag. *Supersedes* #321's "behind the portal's feature flag": the portal was built without one (#306, D-87).
- The website and the Software exchange nothing about fines. The Software records none, so `nebamgmt-v3` needs no change.

**Tournament rules**

| Tournament | New fines | Payments and undoing them |
| --- | --- | --- |
| Not started (before its start date, Eastern time) | No | No |
| Scheduled, started | Yes | Yes |
| Truncated | Yes | Yes |
| Completed | Yes | No |
| Cancelled | No | No new payments. An earlier one can be undone |

- New fines at a complete tournament *supersede* D-77 in `docs/design/tournament-portal/README.md`, which says it takes none. #374's Q1 settled this on 2026-12-23.
- New fines at a truncated tournament are allowed (#321's Q3).
- Change, waive and delete work on any unpaid fine, whatever the tournament's status.
- A tournament with fines given or paid at it cannot be deleted. In practice a deleted tournament never took place, so it has none.

**Who and where**
- The picker offers bowlers registered at the tournament, reserved or paid, with a search of all bowlers for anyone else.
- A bowler who pays at a tournament they are not registered in is marked paid in the Management Portal, with no tournament. That money is in no tournament's income.
- A fine shows in the year it was given (its tournament's start date) and in the year it was paid. Unpaid fines from any year always show.
- The Management Portal's Home shows how many fines are unpaid.
- A tournament's page lists unpaid fines given up to its last day. It leaves out one given at a later tournament, because no payment date could fit both.

**Permissions**: no new role. Admin, Webmaster, Manager and Tournament Director hold all nine. The names *supersede* the ticket's first draft (`Fines.Apply`, `Fines.EditApplied` and so on).

| Permission | Allows |
| --- | --- |
| `FineTemplates.Create` | Add to the list of fines |
| `FineTemplates.Edit` | Rename, change the default amount, retire, bring back |
| `FineTemplates.Delete` | Delete a fine never given |
| `Fines.View` | See bowler fines and the list of fines. Opens the fines pages in both portals |
| `Fines.Give` | Give a bowler a fine |
| `Fines.Edit` | Change an unpaid bowler fine |
| `Fines.Delete` | Delete an unpaid bowler fine entered by mistake |
| `Fines.Waive` | Waive an unpaid bowler fine |
| `Fines.RecordPayment` | Mark a fine paid, or undo it |

**Non-functional targets**
- **Volume:** a few dozen fines a year (an assumption) and a handful of staff. Nothing is cached. The year's list is paged.
- **Two people at once:** the second save is refused with a 409, never silently overwritten.
- **Money:** a complete tournament's fine income never changes. The API enforces it. Each bowler fine keeps its own copy of the name and amount.
- **Privacy:** names, notes and reasons go only to holders of `Fines.View`. Responses are `no-store`. Notes and waive reasons are `[PrivateData]`, so they stay out of logs and audit entries.
- **Audit:** every change is in the audit log with who made it. A deleted fine leaves no record on any page or report, but the audit log keeps who deleted it and when.
- **Outages:** no new dependency. If the audit store is down, the save still works, as today.
- **Retention:** fines are kept for good, unless deleted as a mistake.

**Page flow**
1. **Tournament Portal, Fines** (`/tournaments/{id}/portal/fines`, replaces `FinesSample`). Two lists: *Unpaid* (given here, plus owed from other tournaments by bowlers registered here) and *Paid or waived* (paid here, plus given here and since waived or paid elsewhere). Modals: give, mark paid (a squad or Finals), change, waive, delete, undo payment.
2. **Management Portal, Fines** (`/management/fines`, group Bowlers). One year at a time, with a filter for unpaid, paid and waived. Mark paid takes a date only. That kind of payment can be undone here. Each row links to its tournament's fines page.
3. **Management Portal, List of fines** (`/management/fines/list`, same module, opened from a button on page 2).

**Pages** (confirmed with the mockups)
- The tournament's fines page is version 1: one list of unpaid fines with the actions on each row. Version 2, a list of bowlers with the chosen one's fines beside it, was not chosen.

**Defaults taken in the Phase 1 draft** (confirmed with the functional draft)
- A payment date is never in the future, and never before the start of the tournament where the fine was given. A payment at a tournament must fall within that tournament's dates.
- The starting list's descriptions come from the recap sheet and the public Things to Know page. The product owner added the white shirt rule to Improper shirt.
- Changing a fine can change which fine it is, the amount, the squad and the note. A wrong bowler or tournament is deleted and given again.
- A waive cannot be undone. Give the fine again.
- A deceased bowler cannot be given a fine.
- Two templates cannot share a name, ignoring case.
- The same bowler can get the same fine twice.
- A tournament cancelled after fines were given takes no new fines or payments. Its unpaid fines can still be changed, waived or deleted, and an earlier payment undone.

## Phase 1: API

*Code draft, confirmed 2026-12-24.* Nothing here has been compiled.

Conventions for every file: file-scoped namespace, `internal sealed` in `Neba.Api`, `public sealed` in Contracts, XML `<summary>` and `<example>` on every public contract property (left out below to save space). Commands never use a cache, because no fines query is cached.

### Domain

`src/Neba.Api.Contracts/Fines/FineLimits.cs` (Contracts, so the pages share them)

```csharp
namespace Neba.Api.Contracts.Fines;

/// <summary>Limits on what staff can enter for a fine.</summary>
public static class FineLimits
{
    public const decimal MaxAmount = 9_999.99m;
    public const int MaxNameLength = 63;
    public const int MaxDescriptionLength = 500;
    public const int MaxNoteLength = 500;
}
```

`src/Neba.Api/Features/Fines/Domain/FineTemplateId.cs` and `BowlerFineId.cs`

```csharp
/// <summary>Unique identifier for a fine template.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct FineTemplateId;

/// <summary>Unique identifier for a bowler fine.</summary>
[StronglyTypedId("ulid-full")]
public readonly partial struct BowlerFineId;
```

`Domain/FineAmount.cs`

```csharp
internal static class FineAmount
{
    /// <summary>Above zero, in whole cents, and at most <see cref="FineLimits.MaxAmount"/>.</summary>
    public static bool IsValid(decimal amount)
        => amount > 0 && amount <= FineLimits.MaxAmount && decimal.Round(amount, 2) == amount;
}
```

`Domain/FineStatus.cs`

```csharp
/// <summary>Whether a <see cref="BowlerFine"/> is still owed.</summary>
public sealed class FineStatus : SmartEnum<FineStatus>
{
    /// <summary>The bowler owes it.</summary>
    public static readonly FineStatus Unpaid = new(nameof(Unpaid), 0);

    /// <summary>Paid in full, in cash.</summary>
    public static readonly FineStatus Paid = new(nameof(Paid), 1);

    /// <summary>The bowler was let off, with a reason.</summary>
    public static readonly FineStatus Waived = new(nameof(Waived), 2);

    private FineStatus(string name, int value) : base(name, value) { }
}
```

`Domain/FineTemplate.cs`

```csharp
/// <summary>An entry in the list of fines: something a bowler can be fined for.</summary>
public sealed class FineTemplate : AggregateRoot
{
    private FineTemplate() { }

    public FineTemplateId Id { get; private init; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;

    /// <summary>What a bowler fine starts at. Changing it leaves fines already given alone.</summary>
    public decimal DefaultAmount { get; private set; }

    /// <summary>A retired fine stays on record and cannot be given.</summary>
    public bool IsRetired { get; private set; }

    /// <summary>Row version; a save over someone else's change is refused.</summary>
    public uint Version { get; internal set; }

    public static ErrorOr<FineTemplate> Create(string name, string description, decimal defaultAmount)
    {
        var template = new FineTemplate { Id = FineTemplateId.New() };
        var updated = template.Update(name, description, defaultAmount, isRetired: false);

        return updated.IsError ? updated.Errors : template;
    }

    public ErrorOr<Updated> Update(string name, string description, decimal defaultAmount, bool isRetired)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return FineTemplateErrors.NameRequired;
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return FineTemplateErrors.DescriptionRequired;
        }

        if (!FineAmount.IsValid(defaultAmount))
        {
            return FineTemplateErrors.DefaultAmountInvalid;
        }

        Name = name.Trim();
        Description = description.Trim();
        DefaultAmount = defaultAmount;
        IsRetired = isRetired;

        return Result.Updated;
    }

    /// <summary>A fine that has been given can be retired, not deleted.</summary>
    public static ErrorOr<Success> EnsureCanDelete(bool hasBeenGiven)
        => hasBeenGiven ? FineTemplateErrors.HasBeenGiven : Result.Success;
}
```

`Domain/FineTournamentFacts.cs`

```csharp
/// <summary>What a fine needs to know about a tournament. The handler reads it; the fine applies the rules.</summary>
internal sealed record FineTournamentFacts
{
    public required TournamentId Id { get; init; }
    public required TournamentStatus Status { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly EndDate { get; init; }
    public required IReadOnlyCollection<SquadId> SquadIds { get; init; }

    /// <summary>Takes new fines once started, unless cancelled.</summary>
    public ErrorOr<Success> EnsureTakesFines(DateOnly today)
        => Status switch
        {
            _ when Status == TournamentStatus.Cancelled => BowlerFineErrors.TournamentCancelled,
            _ when today < StartDate => BowlerFineErrors.TournamentNotStarted,
            _ => Result.Success,
        };

    /// <summary>As <see cref="EnsureTakesFines"/>, and not once complete: its income is settled.</summary>
    public ErrorOr<Success> EnsureTakesPayments(DateOnly today)
        => Status == TournamentStatus.Completed ? BowlerFineErrors.TournamentComplete : EnsureTakesFines(today);

    public ErrorOr<Success> EnsureHasSquad(SquadId? squadId)
        => squadId is { } id && !SquadIds.Contains(id) ? BowlerFineErrors.SquadNotInTournament : Result.Success;
}
```

`Domain/BowlerFine.cs`

```csharp
/// <summary>One fine given to one bowler at a tournament.</summary>
public sealed class BowlerFine : AggregateRoot
{
    private BowlerFine() { }

    public BowlerFineId Id { get; private init; }
    public BowlerId BowlerId { get; private init; }
    public FineTemplateId FineTemplateId { get; private set; }

    /// <summary>The template's name when the fine was given or last changed. A later rename leaves it alone.</summary>
    public string Name { get; private set; } = string.Empty;

    public decimal Amount { get; private set; }

    [PrivateData]
    public string? Note { get; private set; }

    public FineStatus Status { get; private set; } = FineStatus.Unpaid;

    public TournamentId GivenTournamentId { get; private init; }
    public SquadId? GivenSquadId { get; private set; }

    public DateOnly? PaidOn { get; private set; }

    /// <summary>Where it was paid; null for a payment between tournaments.</summary>
    public TournamentId? PaidTournamentId { get; private set; }

    /// <summary>The squad it was paid on; null for the finals, or between tournaments.</summary>
    public SquadId? PaidSquadId { get; private set; }

    [PrivateData]
    public string? WaiveReason { get; private set; }

    /// <summary>Row version; a save over someone else's change is refused.</summary>
    public uint Version { get; internal set; }

    // EF-only navigations for the foreign keys in BowlerFineConfiguration.
    internal Bowler Bowler { get; init; } = null!;
    internal Tournament GivenTournament { get; init; } = null!;
    internal Squad? GivenSquad { get; init; }
    internal Tournament? PaidTournament { get; init; }
    internal Squad? PaidSquad { get; init; }

    internal static ErrorOr<BowlerFine> Give(
        BowlerId bowlerId, bool isBowlerDeceased, FineTemplate template, decimal amount, string? note,
        FineTournamentFacts tournament, SquadId? squadId, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(tournament);

        var takesFines = tournament.EnsureTakesFines(today);
        if (takesFines.IsError)
        {
            return takesFines.Errors;
        }

        if (isBowlerDeceased)
        {
            return BowlerFineErrors.BowlerNotSelectable;
        }

        if (template.IsRetired)
        {
            return BowlerFineErrors.TemplateRetired;
        }

        var fine = new BowlerFine
        {
            Id = BowlerFineId.New(),
            BowlerId = bowlerId,
            GivenTournamentId = tournament.Id,
        };
        var set = fine.SetDetails(template, amount, note, tournament, squadId);

        return set.IsError ? set.Errors : fine;
    }

    /// <summary>Changes an unpaid fine. It may keep a template retired since, but not move to a retired one.</summary>
    internal ErrorOr<Updated> Change(
        FineTemplate template, decimal amount, string? note, FineTournamentFacts givenTournament, SquadId? squadId)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(givenTournament);

        if (Status != FineStatus.Unpaid)
        {
            return BowlerFineErrors.NotUnpaid(Status);
        }

        return template.IsRetired && template.Id != FineTemplateId
            ? BowlerFineErrors.TemplateRetired
            : SetDetails(template, amount, note, givenTournament, squadId);
    }

    /// <param name="paidAt">The tournament it was paid at, or null for a payment between tournaments.</param>
    /// <param name="givenTournamentStart">The first day it could have been paid.</param>
    internal ErrorOr<Updated> RecordPayment(
        DateOnly paidOn, FineTournamentFacts? paidAt, SquadId? squadId, DateOnly givenTournamentStart, DateOnly today)
    {
        if (Status != FineStatus.Unpaid)
        {
            return BowlerFineErrors.NotUnpaid(Status);
        }

        if (paidAt is null && squadId is not null)
        {
            return BowlerFineErrors.SquadNeedsTournament;
        }

        if (paidAt is not null)
        {
            var takesPayments = paidAt.EnsureTakesPayments(today);
            if (takesPayments.IsError)
            {
                return takesPayments.Errors;
            }

            var hasSquad = paidAt.EnsureHasSquad(squadId);
            if (hasSquad.IsError)
            {
                return hasSquad.Errors;
            }

            if (paidOn < paidAt.StartDate || paidOn > paidAt.EndDate)
            {
                return BowlerFineErrors.PaidOutsideTournament(paidAt.StartDate, paidAt.EndDate);
            }
        }

        if (paidOn > today)
        {
            return BowlerFineErrors.PaidInFuture;
        }

        if (paidOn < givenTournamentStart)
        {
            return BowlerFineErrors.PaidBeforeGiven(givenTournamentStart);
        }

        Status = FineStatus.Paid;
        PaidOn = paidOn;
        PaidTournamentId = paidAt?.Id;
        PaidSquadId = squadId;

        return Result.Updated;
    }

    /// <param name="paidTournamentStatus">The status of the tournament it was paid at; null for none.</param>
    internal ErrorOr<Updated> UndoPayment(TournamentStatus? paidTournamentStatus)
    {
        if (Status != FineStatus.Paid)
        {
            return BowlerFineErrors.NotPaid;
        }

        if (paidTournamentStatus == TournamentStatus.Completed)
        {
            return BowlerFineErrors.TournamentComplete;
        }

        Status = FineStatus.Unpaid;
        PaidOn = null;
        PaidTournamentId = null;
        PaidSquadId = null;

        return Result.Updated;
    }

    internal ErrorOr<Updated> Waive(string reason)
    {
        if (Status != FineStatus.Unpaid)
        {
            return BowlerFineErrors.NotUnpaid(Status);
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return BowlerFineErrors.WaiveReasonRequired;
        }

        Status = FineStatus.Waived;
        WaiveReason = reason.Trim();

        return Result.Updated;
    }

    internal ErrorOr<Success> EnsureCanDelete()
        => Status == FineStatus.Unpaid ? Result.Success : BowlerFineErrors.NotUnpaid(Status);

    private ErrorOr<Updated> SetDetails(
        FineTemplate template, decimal amount, string? note, FineTournamentFacts givenTournament, SquadId? squadId)
    {
        if (!FineAmount.IsValid(amount))
        {
            return BowlerFineErrors.AmountInvalid;
        }

        var hasSquad = givenTournament.EnsureHasSquad(squadId);
        if (hasSquad.IsError)
        {
            return hasSquad.Errors;
        }

        // Keeping the same template keeps the name the fine was given under.
        if (FineTemplateId != template.Id)
        {
            FineTemplateId = template.Id;
            Name = template.Name;
        }

        Amount = amount;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        GivenSquadId = squadId;

        return Result.Updated;
    }
}
```

`Domain/FineTemplateErrors.cs` and `Domain/BowlerFineErrors.cs`: `internal static class`, same shape as `OilPatternErrors`. The descriptions are shown to staff.

| Error | Type | Code | Description |
| --- | --- | --- | --- |
| `FineTemplateErrors.NameRequired` | Validation | `FineTemplate.Name.Required` | Name is required. |
| `.DescriptionRequired` | Validation | `FineTemplate.Description.Required` | Description is required. |
| `.DefaultAmountInvalid` | Validation | `FineTemplate.DefaultAmount.Invalid` | The default amount must be above $0, in whole cents, and at most $9,999.99. |
| `.NotFound(id)` | NotFound | `FineTemplate.NotFound` | The fine was not found. |
| `.NameTaken` | Conflict | `FineTemplate.Name.Taken` | The list already has a fine with this name. |
| `.HasBeenGiven` | Conflict | `FineTemplate.HasBeenGiven` | This fine has been given, so it cannot be deleted. Retire it instead. |
| `.ConcurrentChange` | Conflict | `FineTemplate.ConcurrentChange` | Someone else changed this fine. Reload it and try again. |
| `BowlerFineErrors.NotFound(id)` | NotFound | `BowlerFine.NotFound` | The fine was not found. |
| `.TournamentNotFound(id)` | NotFound | `BowlerFine.Tournament.NotFound` | The tournament was not found. |
| `.TemplateNotFound` | Validation | `BowlerFine.Template.NotFound` | This fine is no longer in the list. |
| `.BowlerNotSelectable` | Validation | `BowlerFine.Bowler.NotSelectable` | This bowler cannot be chosen. |
| `.PaidTournamentNotFound` | Validation | `BowlerFine.PaidTournament.NotFound` | The tournament it was paid at was not found. |
| `.AmountInvalid` | Validation | `BowlerFine.Amount.Invalid` | The amount must be above $0, in whole cents, and at most $9,999.99. |
| `.SquadNotInTournament` | Validation | `BowlerFine.Squad.NotInTournament` | This squad is not in the tournament. |
| `.SquadNeedsTournament` | Validation | `BowlerFine.Squad.NeedsTournament` | A squad needs its tournament. |
| `.PaidInFuture` | Validation | `BowlerFine.PaidOn.InFuture` | The date paid cannot be in the future. |
| `.PaidBeforeGiven(start)` | Validation | `BowlerFine.PaidOn.BeforeGiven` | The date paid cannot be before the tournament where the fine was given, which started {start:MMMM d, yyyy}. |
| `.PaidOutsideTournament(start, end)` | Validation | `BowlerFine.PaidOn.OutsideTournament` | The date paid must be during the tournament, {start:MMMM d} to {end:MMMM d, yyyy}. |
| `.WaiveReasonRequired` | Validation | `BowlerFine.WaiveReason.Required` | A reason is required. |
| `.TemplateRetired` | Conflict | `BowlerFine.Template.Retired` | This fine is retired and cannot be given. |
| `.TournamentCancelled` | Conflict | `BowlerFine.Tournament.Cancelled` | A cancelled tournament takes no fines or payments. |
| `.TournamentNotStarted` | Conflict | `BowlerFine.Tournament.NotStarted` | The tournament has not started. |
| `.TournamentComplete` | Conflict | `BowlerFine.Tournament.Complete` | The tournament is complete, so its payments cannot change. |
| `.NotUnpaid(status)` | Conflict | `BowlerFine.NotUnpaid` | This fine is already {paid or waived}. |
| `.NotPaid` | Conflict | `BowlerFine.NotPaid` | This fine is not paid. |
| `.ConcurrentChange` | Conflict | `BowlerFine.ConcurrentChange` | Someone else changed this fine. Reload it and try again. |

Format the dates with `CultureInfo.InvariantCulture`.

### Database

`src/Neba.Api/Database/Configurations/FineTemplateConfiguration.cs`

```csharp
internal sealed class FineTemplateConfiguration : IEntityTypeConfiguration<FineTemplate>
{
    internal const string ForeignKeyName = "fine_template_id";

    public void Configure(EntityTypeBuilder<FineTemplate> builder)
    {
        builder.ToTable("fine_templates", AppDbContext.DefaultSchema, table =>
            table.HasCheckConstraint("ck_fine_templates_default_amount_positive", "default_amount > 0"));

        builder.ConfigureShadowId();
        builder.Property(template => template.Id).IsUlid();
        builder.HasAlternateKey(template => template.Id);

        // Unique ignoring case. EF cannot model an index on lower(name), so the migration adds ix_fine_templates_name_lower.
        builder.Property(template => template.Name).HasMaxLength(FineLimits.MaxNameLength).IsRequired();
        builder.Property(template => template.Description).HasMaxLength(FineLimits.MaxDescriptionLength).IsRequired();
        builder.Property(template => template.DefaultAmount).HasPrecision(6, 2).IsRequired();
        builder.Property(template => template.IsRetired).IsRequired();

        // As OilPattern.Version.
        builder.Property(template => template.Version).HasColumnName("xmin").HasColumnType("xid").IsRowVersion();
    }
}
```

`src/Neba.Api/Database/Configurations/BowlerFineConfiguration.cs`

```csharp
internal sealed class BowlerFineConfiguration : IEntityTypeConfiguration<BowlerFine>
{
    public void Configure(EntityTypeBuilder<BowlerFine> builder)
    {
        // The numbers are FineStatus values: 1 is Paid, 2 is Waived.
        builder.ToTable("bowler_fines", AppDbContext.DefaultSchema, table =>
        {
            table.HasCheckConstraint("ck_bowler_fines_amount_positive", "amount > 0");
            table.HasCheckConstraint("ck_bowler_fines_paid_on_when_paid", "(status = 1) = (paid_on IS NOT NULL)");
            table.HasCheckConstraint("ck_bowler_fines_reason_when_waived", "(status = 2) = (waive_reason IS NOT NULL)");
            table.HasCheckConstraint("ck_bowler_fines_paid_place_when_paid", "paid_tournament_id IS NULL OR paid_on IS NOT NULL");
            table.HasCheckConstraint("ck_bowler_fines_paid_squad_has_tournament", "paid_squad_id IS NULL OR paid_tournament_id IS NOT NULL");
        });

        builder.ConfigureShadowId();
        builder.Property(fine => fine.Id).IsUlid();
        builder.HasAlternateKey(fine => fine.Id);

        builder.Property(fine => fine.BowlerId).IsUlid(BowlerConfiguration.ForeignKeyName).IsRequired();
        builder.Property(fine => fine.FineTemplateId).IsUlid(FineTemplateConfiguration.ForeignKeyName).IsRequired();
        builder.Property(fine => fine.Name).HasMaxLength(FineLimits.MaxNameLength).IsRequired();
        builder.Property(fine => fine.Amount).HasPrecision(6, 2).IsRequired();
        builder.Property(fine => fine.Note).HasMaxLength(FineLimits.MaxNoteLength);
        builder.Property(fine => fine.Status).HasColumnName("status").IsRequired();
        builder.Property(fine => fine.WaiveReason).HasMaxLength(FineLimits.MaxNoteLength);

        builder.Property(fine => fine.GivenTournamentId).IsUlid("given_tournament_id").IsRequired();

        // Nullable IDs: mapped by hand, as Registration.BowlerMembershipId is.
        builder.Property(fine => fine.GivenSquadId).HasColumnName("given_squad_id").HasMaxLength(26).IsFixedLength();
        builder.Property(fine => fine.PaidTournamentId).HasColumnName("paid_tournament_id").HasMaxLength(26).IsFixedLength();
        builder.Property(fine => fine.PaidSquadId).HasColumnName("paid_squad_id").HasMaxLength(26).IsFixedLength();

        builder.Property(fine => fine.Version).HasColumnName("xmin").HasColumnType("xid").IsRowVersion();

        // NoAction everywhere: nothing that has a fine is deleted from under it. Not Restrict, which PostgreSQL 18
        // reports with an error code that does not surface as ReferenceConstraintException (see OilPatternConfiguration).
        builder.HasOne(fine => fine.Bowler).WithMany()
            .HasForeignKey(fine => fine.BowlerId).HasPrincipalKey(bowler => bowler.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<FineTemplate>().WithMany()
            .HasForeignKey(fine => fine.FineTemplateId).HasPrincipalKey(template => template.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(fine => fine.GivenTournament).WithMany()
            .HasForeignKey(fine => fine.GivenTournamentId).HasPrincipalKey(tournament => tournament.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(fine => fine.GivenSquad).WithMany()
            .HasForeignKey(fine => fine.GivenSquadId).HasPrincipalKey(squad => squad.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(fine => fine.PaidTournament).WithMany()
            .HasForeignKey(fine => fine.PaidTournamentId).HasPrincipalKey(tournament => tournament.Id).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(fine => fine.PaidSquad).WithMany()
            .HasForeignKey(fine => fine.PaidSquadId).HasPrincipalKey(squad => squad.Id).OnDelete(DeleteBehavior.NoAction);

        // EF indexes each foreign key itself. #318 reads by paid tournament.
        builder.HasIndex(fine => fine.Status);
    }
}
```

`AppDbContext`: `public DbSet<FineTemplate> FineTemplates` and `public DbSet<BowlerFine> BowlerFines` in the style of the others; two `ApplyConfiguration` lines after `RegistrationConfiguration`; in `ConfigureConventions`, `UlidTypedIdConverter` for `FineTemplateId` and `BowlerFineId`.

Migration `AddFines`, generated with `dotnet ef migrations add AddFines --context AppDbContext --output-dir Database/Migrations`, then edited by hand:

- Column order. `fine_templates`: `id, domain_id, name, description, default_amount, is_retired`. `bowler_fines`: `id, domain_id, bowler_id, fine_template_id, name, amount, note, given_tournament_id, given_squad_id, status, paid_on, paid_tournament_id, paid_squad_id, waive_reason`.
- Append to `Up` (dropping the tables in `Down` removes both):

```csharp
migrationBuilder.Sql("CREATE UNIQUE INDEX ix_fine_templates_name_lower ON app.fine_templates (lower(name));");

// The starting list. Staff change it from here on, so it is not HasData. #374 finds No-call no-show by its ID.
migrationBuilder.InsertData(
    schema: "app",
    table: "fine_templates",
    columns: ["domain_id", "name", "description", "default_amount", "is_retired"],
    values: new object[,]
    {
        { "01MAJNHX00DQ5AA2RZK9Q060ST", "Incomplete scoresheet", "The shaded areas of the scoresheet were not all filled in.", 10m, false },
        { "01MAJNHX00GSTKNDXGQV1KTCZM", "Improper shirt", "A shirt with no name, a name tag that is not horizontal and securely attached to the back, or a white shirt on a bowler who is not a NEBA champion.", 10m, false },
        { "01MAJNHX00W0VTHPN883T4CDJJ", "No-call no-show", "Reserved a spot, did not cancel and did not come.", 10m, false },
        { "01MAJNHX00V6JYXZ1TFTA83HZD", "Conduct", "Conduct that breaks NEBA's rules.", 25m, false },
    });
```

### Permissions and existing code

`Permission.cs`, a new `#region Fines`. Each summary ends "Held by Admin, Webmaster, Manager and Tournament Director."

```csharp
public static readonly Permissions CreateFineTemplates = new("FineTemplates.Create", "Add to the List of Fines");
public static readonly Permissions EditFineTemplates = new("FineTemplates.Edit", "Edit the List of Fines");
public static readonly Permissions DeleteFineTemplates = new("FineTemplates.Delete", "Delete from the List of Fines");
public static readonly Permissions ViewFines = new("Fines.View", "View Fines");
public static readonly Permissions GiveFines = new("Fines.Give", "Give Fines");
public static readonly Permissions EditFines = new("Fines.Edit", "Edit Fines");
public static readonly Permissions DeleteFines = new("Fines.Delete", "Delete Fines");
public static readonly Permissions WaiveFines = new("Fines.Waive", "Waive Fines");
public static readonly Permissions RecordFinePayments = new("Fines.RecordPayment", "Record Fine Payments");
```

`SecurityRoleSeeder`: all nine under `Webmaster`, `Manager` and `TournamentDirector`.

`DeleteTournamentCommandHandler`, after the `HasHistoricalRecordsAsync` check:

```csharp
// A fine references the tournament with a foreign key, so deleting it would fail as a 500.
if (await appDbContext.BowlerFines.AnyAsync(
        fine => fine.GivenTournamentId == command.TournamentId || fine.PaidTournamentId == command.TournamentId,
        cancellationToken))
{
    return TournamentErrors.HasFines(command.TournamentId);
}
```

`TournamentErrors.HasFines(id)`: `Error.Conflict("Tournament.HasFines", "This tournament has fines given or paid at it and cannot be deleted.")`, with the ID in the metadata like `HasHistoricalRecords`.

`AuditingConfiguration.AppDbContextAuditedTypes`: add `typeof(FineTemplate), typeof(BowlerFine)`.

### Shared pieces (`src/Neba.Api/Features/Fines/`)

`FineTournamentReader.cs`

```csharp
internal static class FineTournamentReader
{
    extension(AppDbContext appDbContext)
    {
        /// <summary>What a fine needs to know about a tournament; null when there is none.</summary>
        public Task<FineTournamentFacts?> ReadFineTournamentAsync(TournamentId id, CancellationToken cancellationToken)
            => appDbContext.Tournaments
                .AsNoTracking()
                .Where(tournament => tournament.Id == id)
                .Select(tournament => new FineTournamentFacts
                {
                    Id = tournament.Id,
                    Status = tournament.Status,
                    StartDate = tournament.StartDate,
                    EndDate = tournament.EndDate,
                    SquadIds = tournament.Squads.Select(squad => squad.Id).ToList(),
                })
                .SingleOrDefaultAsync(cancellationToken);
    }
}
```

`FineSaves.cs`

```csharp
internal static partial class FineSaves
{
    extension(AppDbContext appDbContext)
    {
        /// <summary>Saves, turning a change made by someone else into <paramref name="concurrentChange"/>.</summary>
        public async Task<ErrorOr<Success>> SaveFineChangesAsync(
            Error concurrentChange, ILogger logger, CancellationToken cancellationToken)
        {
            try
            {
                await appDbContext.SaveChangesAsync(cancellationToken);
                return Result.Success;
            }
            catch (DbUpdateConcurrencyException exception)
            {
                logger.LogFineChangedDuringSave(exception, concurrentChange.Code);
                return concurrentChange;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "A fine changed while it was being saved: {ErrorCode}.")]
    private static partial void LogFineChangedDuringSave(this ILogger logger, Exception exception, string errorCode);
}
```

`FineRequestRules.cs`: a copy of `SeriesRequestRules.IsUlid` (another feature's use-case code cannot be reused), with one more rule, because `Ulid.TryParse` accepts any 26 characters:

```csharp
extension<T>(IRuleBuilder<T, string> rule)
{
    public IRuleBuilderOptions<T, string> IsUlid(string label, string codePrefix)
        => rule.NotEmpty().WithErrorCode($"{codePrefix}Required").WithMessage($"{label} is required.")
            .Must(BowlerIdFormat.IsUlid).WithErrorCode($"{codePrefix}InvalidFormat").WithMessage($"{label} must be a 26-character ULID.");
}

extension<T>(IRuleBuilder<T, string?> rule)
{
    /// <summary>As <c>IsUlid</c>, for a value that may be left out.</summary>
    public IRuleBuilderOptions<T, string?> IsUlidWhenGiven(string label, string codePrefix)
        => rule.Must(value => value is null || BowlerIdFormat.IsUlid(value))
            .WithErrorCode($"{codePrefix}InvalidFormat").WithMessage($"{label} must be a 26-character ULID.");
}
```

`FineResultSender.cs`: a copy of `BowlerAddressResultSender` (404, 409 or 422). `FinesEndpointGroup.cs` and `FineTemplatesEndpointGroup.cs`: copies of `OilPatternsEndpointGroup` for `"fines"` (version set `Fines`) and `"fine-templates"` (version set `FineTemplates`). Routes under `/tournaments` use the existing `TournamentsEndpointGroup`; `FeatureBoundaryTests` allows an endpoint group.

`BowlerFineDto.cs` and `BowlerFineQueries.cs`: one projection, used by all three lists.

```csharp
internal sealed record BowlerFineDto
{
    public required BowlerFineId Id { get; init; }
    public required BowlerId BowlerId { get; init; }
    public required Name BowlerName { get; init; }
    public required FineTemplateId FineTemplateId { get; init; }
    public required string Name { get; init; }
    public required decimal Amount { get; init; }
    public string? Note { get; init; }
    public required FineStatus Status { get; init; }
    public required TournamentId GivenTournamentId { get; init; }
    public required string GivenTournamentName { get; init; }
    public required DateOnly GivenTournamentStartDate { get; init; }
    public SquadId? GivenSquadId { get; init; }
    public DateTimeOffset? GivenSquadStartsAt { get; init; }
    public DateOnly? PaidOn { get; init; }
    public TournamentId? PaidTournamentId { get; init; }
    public string? PaidTournamentName { get; init; }
    public SquadId? PaidSquadId { get; init; }
    public DateTimeOffset? PaidSquadStartsAt { get; init; }
    public string? WaiveReason { get; init; }
    public required uint Version { get; init; }
}

internal static class BowlerFineQueries
{
    extension(IQueryable<BowlerFine> fines)
    {
        /// <summary>Newest tournament first, then by name. The ID keeps equal rows from moving between pages.</summary>
        public IOrderedQueryable<BowlerFine> InListOrder()
            => fines
                .OrderByDescending(fine => fine.GivenTournament.StartDate)
                .ThenBy(fine => fine.Bowler.Name.LastName)
                .ThenBy(fine => fine.Bowler.Name.FirstName)
                .ThenBy(fine => fine.Id);

        public IQueryable<BowlerFineDto> SelectDto()
            => fines.Select(fine => new BowlerFineDto
            {
                Id = fine.Id,
                BowlerId = fine.BowlerId,
                BowlerName = fine.Bowler.Name,
                FineTemplateId = fine.FineTemplateId,
                Name = fine.Name,
                Amount = fine.Amount,
                Note = fine.Note,
                Status = fine.Status,
                GivenTournamentId = fine.GivenTournamentId,
                GivenTournamentName = fine.GivenTournament.Name,
                GivenTournamentStartDate = fine.GivenTournament.StartDate,
                GivenSquadId = fine.GivenSquadId,
                GivenSquadStartsAt = fine.GivenSquad == null ? (DateTimeOffset?)null : fine.GivenSquad.BowlingDateTimeUtc,
                PaidOn = fine.PaidOn,
                PaidTournamentId = fine.PaidTournamentId,
                PaidTournamentName = fine.PaidTournament == null ? null : fine.PaidTournament.Name,
                PaidSquadId = fine.PaidSquadId,
                PaidSquadStartsAt = fine.PaidSquad == null ? (DateTimeOffset?)null : fine.PaidSquad.BowlingDateTimeUtc,
                WaiveReason = fine.WaiveReason,
                Version = fine.Version,
            });
    }
}
```

`BowlerFineMapping.cs`: `extension(BowlerFineDto fine) { public BowlerFineResponse ToResponse() }`. IDs as strings, `BowlerName.ToListName()`, `Status.Name`, and both squad times converted to Eastern time with `TimeZoneInfo.ConvertTime(value, EasternTimeZone.Instance)`, as `ListLaneAssignmentsQueryHandler` does.

### Contracts (`src/Neba.Api.Contracts/Fines/`)

```csharp
public sealed record BowlerFineResponse
{
    public required string Id { get; init; }
    public required string BowlerId { get; init; }
    public required string BowlerName { get; init; }          // "Pell, Marcus"
    public required string FineTemplateId { get; init; }
    public required string Name { get; init; }
    public required decimal Amount { get; init; }
    [PrivateData] public string? Note { get; init; }
    [OpenApiSmartEnum("FineStatus")] public required string Status { get; init; }
    public required string GivenTournamentId { get; init; }
    public required string GivenTournamentName { get; init; }
    public required DateOnly GivenTournamentStartDate { get; init; }
    public string? GivenSquadId { get; init; }
    public DateTimeOffset? GivenSquadStartsAt { get; init; }
    public DateOnly? PaidOn { get; init; }
    public string? PaidTournamentId { get; init; }
    public string? PaidTournamentName { get; init; }
    public string? PaidSquadId { get; init; }
    public DateTimeOffset? PaidSquadStartsAt { get; init; }
    [PrivateData] public string? WaiveReason { get; init; }
    public required uint Version { get; init; }
}

public sealed record FineTemplateResponse
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required decimal DefaultAmount { get; init; }
    public required bool IsRetired { get; init; }
    /// <summary>Whether any bowler was given it. If so it can be retired, not deleted.</summary>
    public required bool HasBeenGiven { get; init; }
    public required uint Version { get; init; }
}

public sealed record FineCountsResponse { public required int Unpaid { get; init; } }

public sealed record RegisteredBowlerResponse
{
    public required string BowlerId { get; init; }
    public required string BowlerName { get; init; }          // "Pell, Marcus"
    public string? UsbcId { get; init; }                      // tells two bowlers with one name apart
}

public sealed record FineTemplateInput
{
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required decimal DefaultAmount { get; init; }
}
public sealed record CreateFineTemplateRequest { public required FineTemplateInput FineTemplate { get; init; } }
public sealed record CreatedFineTemplateResponse { public required string Id { get; init; } }
public sealed record UpdateFineTemplateRequest
{
    public required string FineTemplateId { get; init; }      // from the route
    public required uint Version { get; init; }
    public required FineTemplateInput FineTemplate { get; init; }
    public required bool IsRetired { get; init; }
}

public sealed record BowlerFineInput
{
    public required string FineTemplateId { get; init; }
    public required decimal Amount { get; init; }
    public string? SquadId { get; init; }
    [PrivateData] public string? Note { get; init; }
}
public sealed record GiveFineRequest
{
    public required string TournamentId { get; init; }        // from the route
    public required string BowlerId { get; init; }
    public required BowlerFineInput Fine { get; init; }
}
public sealed record GivenFineResponse { public required string Id { get; init; } }
public sealed record EditFineRequest
{
    public required string FineId { get; init; }              // from the route
    public required uint Version { get; init; }
    public required BowlerFineInput Fine { get; init; }
}
public sealed record WaiveFineRequest
{
    public required string FineId { get; init; }
    public required uint Version { get; init; }
    [PrivateData] public required string Reason { get; init; }
}
public sealed record RecordFinePaymentRequest
{
    public required string FineId { get; init; }
    public required uint Version { get; init; }
    public required DateOnly PaidOn { get; init; }
    public string? TournamentId { get; init; }                // null: paid between tournaments
    public string? SquadId { get; init; }                     // null with a tournament: paid during the finals
}

/// <summary>What the year's list can be narrowed to. The names of FineStatus.</summary>
public static class FineStatusValues
{
    public const string Unpaid = "Unpaid";
    public const string Paid = "Paid";
    public const string Waived = "Waived";
}
```

One use-case folder for each request and response, as in `Contracts/OilPatterns`. `BowlerFineResponse`, the two inputs, `FineLimits` and `FineStatusValues` sit in `Fines/`.

`IFinesApi.cs`

```csharp
public interface IFinesApi
{
    [Get("/fine-templates")]
    Task<IApiResponse<CollectionResponse<FineTemplateResponse>>> ListFineTemplatesAsync(CancellationToken cancellationToken = default);

    [Post("/fine-templates")]
    Task<IApiResponse<CreatedFineTemplateResponse>> CreateFineTemplateAsync([Body] CreateFineTemplateRequest request, CancellationToken cancellationToken = default);

    [Put("/fine-templates/{fineTemplateId}")]
    Task<IApiResponse> UpdateFineTemplateAsync(string fineTemplateId, [Body] UpdateFineTemplateRequest request, CancellationToken cancellationToken = default);

    [Delete("/fine-templates/{fineTemplateId}")]
    Task<IApiResponse> DeleteFineTemplateAsync(string fineTemplateId, CancellationToken cancellationToken = default);

    [Get("/tournaments/{tournamentId}/fines")]
    Task<IApiResponse<CollectionResponse<BowlerFineResponse>>> ListTournamentFinesAsync(string tournamentId, CancellationToken cancellationToken = default);

    [Get("/tournaments/{tournamentId}/outstanding-fines")]
    Task<IApiResponse<CollectionResponse<BowlerFineResponse>>> ListOutstandingFinesAsync(string tournamentId, CancellationToken cancellationToken = default);

    [Get("/tournaments/{tournamentId}/registered-bowlers")]
    Task<IApiResponse<CollectionResponse<RegisteredBowlerResponse>>> ListRegisteredBowlersAsync(string tournamentId, CancellationToken cancellationToken = default);

    [Post("/tournaments/{tournamentId}/fines")]
    Task<IApiResponse<GivenFineResponse>> GiveFineAsync(string tournamentId, [Body] GiveFineRequest request, CancellationToken cancellationToken = default);

    [Get("/fines")]
    Task<IApiResponse<PaginationResponse<BowlerFineResponse>>> ListFinesAsync(int year, string? status = null, int page = 1, int pageSize = 25, CancellationToken cancellationToken = default);

    [Get("/fines/counts")]
    Task<IApiResponse<FineCountsResponse>> GetFineCountsAsync(CancellationToken cancellationToken = default);

    [Put("/fines/{fineId}")]
    Task<IApiResponse> EditFineAsync(string fineId, [Body] EditFineRequest request, CancellationToken cancellationToken = default);

    [Delete("/fines/{fineId}")]
    Task<IApiResponse> DeleteFineAsync(string fineId, uint version, CancellationToken cancellationToken = default);

    [Put("/fines/{fineId}/waiver")]
    Task<IApiResponse> WaiveFineAsync(string fineId, [Body] WaiveFineRequest request, CancellationToken cancellationToken = default);

    [Put("/fines/{fineId}/payment")]
    Task<IApiResponse> RecordFinePaymentAsync(string fineId, [Body] RecordFinePaymentRequest request, CancellationToken cancellationToken = default);

    [Delete("/fines/{fineId}/payment")]
    Task<IApiResponse> UndoFinePaymentAsync(string fineId, uint version, CancellationToken cancellationToken = default);
}
```

The route parameter names match the request property names (`{tournamentId}`, `{fineId}`, `{fineTemplateId}`), so FastEndpoints binds the route value over the body.

### Endpoints and handlers

One folder for each row under `Features/Fines/`, with Endpoint, Summary, Validator, Command or Query, and Handler.

| Folder | Verb and route in the endpoint | Group | Permission | Success | Errors besides 401 and 403 |
| --- | --- | --- | --- | --- | --- |
| `ListFineTemplates` | `Get("")` | FineTemplates | `ViewFines` | 200 | |
| `CreateFineTemplate` | `Post("")` | FineTemplates | `CreateFineTemplates` | 201 | 400, 409, 422 |
| `UpdateFineTemplate` | `Put("{fineTemplateId}")` | FineTemplates | `EditFineTemplates` | 204 | 400, 404, 409, 422 |
| `DeleteFineTemplate` | `Delete("{fineTemplateId}")` | FineTemplates | `DeleteFineTemplates` | 204 | 400, 409 |
| `ListTournamentFines` | `Get("{tournamentId}/fines")` | Tournaments | `ViewFines` | 200 | 400, 404 |
| `ListOutstandingFines` | `Get("{tournamentId}/outstanding-fines")` | Tournaments | `ViewFines` | 200 | 400, 404 |
| `ListRegisteredBowlers` | `Get("{tournamentId}/registered-bowlers")` | Tournaments | `GiveFines` | 200 | 400, 404 |
| `GiveFine` | `Post("{tournamentId}/fines")` | Tournaments | `GiveFines` | 201 | 400, 404, 409, 422 |
| `ListFines` | `Get("")` | Fines | `ViewFines` | 200 | 400 |
| `GetFineCounts` | `Get("counts")` | Fines | `ViewFines` | 200 | |
| `EditFine` | `Put("{fineId}")` | Fines | `EditFines` | 204 | 400, 404, 409, 422 |
| `DeleteFine` | `Delete("{fineId}")` | Fines | `DeleteFines` | 204 | 400, 409 |
| `WaiveFine` | `Put("{fineId}/waiver")` | Fines | `WaiveFines` | 204 | 400, 404, 409, 422 |
| `RecordFinePayment` | `Put("{fineId}/payment")` | Fines | `RecordFinePayments` | 204 | 400, 404, 409, 422 |
| `UndoFinePayment` | `Delete("{fineId}/payment")` | Fines | `RecordFinePayments` | 204 | 400, 404, 409 |

Every endpoint has the shape below. The table gives what differs. `WithName` is the folder's name, and the tag is `Admin`.

```csharp
internal sealed class GiveFineEndpoint(Messaging.ICommandHandler<GiveFineCommand, BowlerFineId> commandHandler)
    : Endpoint<GiveFineRequest, GivenFineResponse>
{
    public override void Configure()
    {
        Post("{tournamentId}/fines");
        Group<TournamentsEndpointGroup>();

        Options(options => options
            .WithVersionSet("Tournaments")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.GiveFines.PolicyName);
        PreProcessor<NoStorePreProcessor<GiveFineRequest>>();

        Description(description => description
            .WithName("GiveFine")
            .WithTags("Admin")
            .Produces<GivenFineResponse>(StatusCodes.Status201Created)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(GiveFineRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(
            new GiveFineCommand
            {
                TournamentId = new TournamentId(req.TournamentId),
                BowlerId = new BowlerId(req.BowlerId),
                FineTemplateId = new FineTemplateId(req.Fine.FineTemplateId),
                Amount = req.Fine.Amount,
                SquadId = req.Fine.SquadId is { } squadId ? new SquadId(squadId) : null,
                Note = req.Fine.Note,
            }, ct);

        if (result.IsError)
        {
            await FineResultSender.SendAsync(result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // No single-fine GET exists, so 201 carries the ID and no Location, as CreateUserEndpoint does.
        // Stryker disable once Statement
        await Send.ResponseAsync(new GivenFineResponse { Id = result.Value.Value.ToString() }, StatusCodes.Status201Created, ct);
    }
}
```

**Queries.** A handler that answers `ErrorOr` of a collection returns `ToErrorOr()`: C# does not convert to `ErrorOr<T>` by itself when `T` is an interface.

```csharp
// ListFineTemplates: IQuery<IReadOnlyCollection<FineTemplateDto>>. Never paged: a handful of rows.
=> await appDbContext.FineTemplates
    .AsNoTracking()
    .OrderBy(template => template.IsRetired)
    .ThenBy(template => template.Name)
    .Select(template => new FineTemplateDto
    {
        Id = template.Id,
        Name = template.Name,
        Description = template.Description,
        DefaultAmount = template.DefaultAmount,
        IsRetired = template.IsRetired,
        HasBeenGiven = appDbContext.BowlerFines.Any(fine => fine.FineTemplateId == template.Id),
        Version = template.Version,
    })
    .ToListAsync(cancellationToken);

// ListTournamentFines: IQuery<ErrorOr<IReadOnlyCollection<BowlerFineDto>>>
if (!await appDbContext.Tournaments.AnyAsync(tournament => tournament.Id == query.TournamentId, cancellationToken))
{
    return BowlerFineErrors.TournamentNotFound(query.TournamentId);
}

IReadOnlyCollection<BowlerFineDto> fines = await appDbContext.BowlerFines
    .AsNoTracking()
    .Where(fine => fine.GivenTournamentId == query.TournamentId || fine.PaidTournamentId == query.TournamentId)
    .InListOrder()
    .SelectDto()
    .ToListAsync(cancellationToken);

return fines.ToErrorOr();

// ListOutstandingFines: IQuery<ErrorOr<IReadOnlyCollection<BowlerFineDto>>>
var tournament = await appDbContext.Tournaments
    .AsNoTracking()
    .Where(tournament => tournament.Id == query.TournamentId)
    // Squad.Tournament is not a mapped navigation, so go through the tournament's squads.
    .Select(tournament => new { tournament.EndDate, SquadIds = tournament.Squads.Select(squad => squad.Id).ToList() })
    .SingleOrDefaultAsync(cancellationToken);
if (tournament is null)
{
    return BowlerFineErrors.TournamentNotFound(query.TournamentId);
}

IReadOnlyCollection<BowlerFineDto> fines = await appDbContext.BowlerFines
    .AsNoTracking()
    .Where(fine => fine.Status == FineStatus.Unpaid
        // A fine from a later tournament can never be paid at this one: no date fits both.
        && fine.GivenTournament.StartDate <= tournament.EndDate
        && appDbContext.Registrations.Any(registration =>
            registration.BowlerId == fine.BowlerId && tournament.SquadIds.Contains(registration.SquadId)))
    .InListOrder()
    .SelectDto()
    .ToListAsync(cancellationToken);

return fines.ToErrorOr();

// ListRegisteredBowlers: reads the tournament the same way, without EndDate, then:
IReadOnlyCollection<RegisteredBowlerDto> bowlers = await appDbContext.Bowlers
    .AsNoTracking()
    // Deceased bowlers cannot be picked (docs/learnings/backend.md, "Deceased bowlers").
    .Where(bowler => !bowler.IsDeceased
        && appDbContext.Registrations.Any(registration =>
            registration.BowlerId == bowler.Id && tournament.SquadIds.Contains(registration.SquadId)))
    .OrderBy(bowler => bowler.Name.LastName)
    .ThenBy(bowler => bowler.Name.FirstName)
    .Select(bowler => new RegisteredBowlerDto { Id = bowler.Id, Name = bowler.Name, UsbcId = bowler.UsbcId })
    .ToListAsync(cancellationToken);

return bowlers.ToErrorOr();

// ListFines: ListFinesQuery { int Year; FineStatus? Status; int Page; int PageSize } : IPaginationQuery
var fines = appDbContext.BowlerFines
    .AsNoTracking()
    .Where(fine => fine.Status == FineStatus.Unpaid
        || fine.GivenTournament.StartDate.Year == query.Year
        || (fine.PaidOn != null && fine.PaidOn.Value.Year == query.Year));

if (query.Status is { } status)
{
    fines = fines.Where(fine => fine.Status == status);
}

var totalItems = await fines.CountAsync(cancellationToken);
var items = await fines.InListOrder().ApplyPagination(query).SelectDto().ToListAsync(cancellationToken);

return new PagedResult<BowlerFineDto>(items, totalItems);

// GetFineCounts
=> new FineCountsDto
{
    Unpaid = await appDbContext.BowlerFines.CountAsync(fine => fine.Status == FineStatus.Unpaid, cancellationToken),
};
```

**Commands for the list of fines**

```csharp
// CreateFineTemplateCommandHandler : ICommandHandler<CreateFineTemplateCommand, FineTemplateId>
var created = FineTemplate.Create(command.Name, command.Description, command.DefaultAmount);
if (created.IsError)
{
    return created.Errors;
}

appDbContext.FineTemplates.Add(created.Value);

try
{
    await appDbContext.SaveChangesAsync(cancellationToken);
}
// The name is the only thing a new row can clash on; the ID is new.
catch (UniqueConstraintException exception)
{
    logger.LogFineTemplateNameTaken(exception);
    return FineTemplateErrors.NameTaken;
}

return created.Value.Id;

// UpdateFineTemplateCommandHandler : ICommandHandler<UpdateFineTemplateCommand, Updated>
var template = await appDbContext.FineTemplates
    .SingleOrDefaultAsync(t => t.Id == command.FineTemplateId, cancellationToken);

if (template is null)
{
    return FineTemplateErrors.NotFound(command.FineTemplateId);
}

if (template.Version != command.Version)
{
    return FineTemplateErrors.ConcurrentChange;
}

var updated = template.Update(command.Name, command.Description, command.DefaultAmount, command.IsRetired);
if (updated.IsError)
{
    return updated.Errors;
}

try
{
    var saved = await appDbContext.SaveFineChangesAsync(FineTemplateErrors.ConcurrentChange, logger, cancellationToken);
    return saved.IsError ? saved.Errors : Result.Updated;
}
catch (UniqueConstraintException exception)
{
    logger.LogFineTemplateNameTaken(exception);
    return FineTemplateErrors.NameTaken;
}

// DeleteFineTemplateCommandHandler : ICommandHandler<DeleteFineTemplateCommand, Deleted>
var template = await appDbContext.FineTemplates
    .SingleOrDefaultAsync(t => t.Id == command.FineTemplateId, cancellationToken);

if (template is null)
{
    return Result.Deleted;
}

var canDelete = FineTemplate.EnsureCanDelete(
    await appDbContext.BowlerFines.AnyAsync(fine => fine.FineTemplateId == command.FineTemplateId, cancellationToken));
if (canDelete.IsError)
{
    return canDelete.Errors;
}

appDbContext.FineTemplates.Remove(template);

try
{
    var saved = await appDbContext.SaveFineChangesAsync(FineTemplateErrors.ConcurrentChange, logger, cancellationToken);
    return saved.IsError ? saved.Errors : Result.Deleted;
}
catch (ReferenceConstraintException exception)
{
    // Someone gave the fine after the check above.
    logger.LogFineTemplateGivenDuringDelete(exception, command.FineTemplateId);
    return FineTemplateErrors.HasBeenGiven;
}
```

`LogFineTemplateNameTaken` never logs the name. Deleting a template takes no version: nothing about it can be lost once it was never given.

**Commands for bowler fines.** Each takes `AppDbContext`, `TimeProvider` where it needs today's date, and its logger. Today is `EasternTimeZone.DateOf(timeProvider.GetUtcNow())`.

```csharp
// GiveFineCommandHandler : ICommandHandler<GiveFineCommand, BowlerFineId>
var tournament = await appDbContext.ReadFineTournamentAsync(command.TournamentId, cancellationToken);
if (tournament is null)
{
    return BowlerFineErrors.TournamentNotFound(command.TournamentId);
}

var bowler = await appDbContext.Bowlers
    .AsNoTracking()
    .Where(b => b.Id == command.BowlerId)
    .Select(b => new { b.IsDeceased })
    .SingleOrDefaultAsync(cancellationToken);
if (bowler is null)
{
    return BowlerFineErrors.BowlerNotSelectable;
}

var template = await appDbContext.FineTemplates
    .AsNoTracking()
    .SingleOrDefaultAsync(t => t.Id == command.FineTemplateId, cancellationToken);
if (template is null)
{
    return BowlerFineErrors.TemplateNotFound;
}

var given = BowlerFine.Give(
    command.BowlerId, bowler.IsDeceased, template, command.Amount, command.Note, tournament, command.SquadId,
    EasternTimeZone.DateOf(timeProvider.GetUtcNow()));
if (given.IsError)
{
    return given.Errors;
}

appDbContext.BowlerFines.Add(given.Value);

try
{
    await appDbContext.SaveChangesAsync(cancellationToken);
}
catch (ReferenceConstraintException exception)
{
    // Staff deleted the fine from the list after the read above. A tournament, squad or bowler deleted in that same
    // moment gets this message too, which is accepted: it is rarer still, and nothing is saved.
    logger.LogTemplateGoneDuringGive(exception, command.FineTemplateId);
    return BowlerFineErrors.TemplateNotFound;
}

return given.Value.Id;

// The start of EditFine, WaiveFine, RecordFinePayment and UndoFinePayment
var fine = await appDbContext.BowlerFines.SingleOrDefaultAsync(f => f.Id == command.FineId, cancellationToken);
if (fine is null)
{
    return BowlerFineErrors.NotFound(command.FineId);
}

if (fine.Version != command.Version)
{
    return BowlerFineErrors.ConcurrentChange;
}

// The end of all four, where changed is the aggregate's answer
if (changed.IsError)
{
    return changed.Errors;
}

var saved = await appDbContext.SaveFineChangesAsync(BowlerFineErrors.ConcurrentChange, logger, cancellationToken);
return saved.IsError ? saved.Errors : Result.Updated;

// EditFine, in between. The foreign key guarantees the tournament.
var template = await appDbContext.FineTemplates
    .AsNoTracking()
    .SingleOrDefaultAsync(t => t.Id == command.FineTemplateId, cancellationToken);
if (template is null)
{
    return BowlerFineErrors.TemplateNotFound;
}

var given = await appDbContext.ReadFineTournamentAsync(fine.GivenTournamentId, cancellationToken);
var changed = fine.Change(template, command.Amount, command.Note, given!, command.SquadId);

// WaiveFine
var changed = fine.Waive(command.Reason);

// RecordFinePayment
FineTournamentFacts? paidAt = null;
if (command.TournamentId is { } tournamentId)
{
    paidAt = await appDbContext.ReadFineTournamentAsync(tournamentId, cancellationToken);
    if (paidAt is null)
    {
        return BowlerFineErrors.PaidTournamentNotFound;
    }
}

var givenStart = await appDbContext.Tournaments
    .Where(tournament => tournament.Id == fine.GivenTournamentId)
    .Select(tournament => tournament.StartDate)
    .SingleAsync(cancellationToken);

var changed = fine.RecordPayment(
    command.PaidOn, paidAt, command.SquadId, givenStart, EasternTimeZone.DateOf(timeProvider.GetUtcNow()));

// UndoFinePayment
var paidTournamentStatus = fine.PaidTournamentId is { } paidId
    ? await appDbContext.Tournaments
        .Where(tournament => tournament.Id == paidId)
        .Select(tournament => tournament.Status)
        .SingleAsync(cancellationToken)
    : null;
var changed = fine.UndoPayment(paidTournamentStatus);

// DeleteFineCommandHandler : ICommandHandler<DeleteFineCommand, Deleted>
var fine = await appDbContext.BowlerFines.SingleOrDefaultAsync(f => f.Id == command.FineId, cancellationToken);
if (fine is null)
{
    return Result.Deleted;
}

if (fine.Version != command.Version)
{
    return BowlerFineErrors.ConcurrentChange;
}

var canDelete = fine.EnsureCanDelete();
if (canDelete.IsError)
{
    return canDelete.Errors;
}

appDbContext.BowlerFines.Remove(fine);
var saved = await appDbContext.SaveFineChangesAsync(BowlerFineErrors.ConcurrentChange, logger, cancellationToken);
return saved.IsError ? saved.Errors : Result.Deleted;
```

**Accepted gap:** a tournament can complete in the moment between reading its status and saving a payment. Completing happens once per tournament, by one person, so no lock is taken.

**Validators** (structure only)

| Request | Rules |
| --- | --- |
| `FineTemplateInput` | Name and description not empty and within `FineLimits`; `DefaultAmount` above 0, at most the limit, two decimals |
| `BowlerFineInput` | `FineTemplateId` is a ULID; `SquadId` a ULID when given; amount as above; note within the limit |
| `UpdateFineTemplateRequest`, `EditFineRequest`, `GiveFineRequest` | IDs are ULIDs; the input is not null, then its own validator |
| `WaiveFineRequest` | `FineId` is a ULID; reason not empty and within `MaxNoteLength` |
| `RecordFinePaymentRequest` | `FineId` is a ULID; `TournamentId` and `SquadId` ULIDs when given; `PaidOn` not the default date |
| `DeleteFineRequest`, `UndoFinePaymentRequest` (internal, `[BindFrom]`) | `FineId` is a ULID; `uint? Version` not null |
| `ListFinesRequest` (internal, `[BindFrom]`) | Year from 2000 to 2100; status null or a `FineStatus` name; page at least 1; page size 1 to 100 |
| The three tournament lists, `DeleteFineTemplateRequest` (internal, `[BindFrom]`) | The ID is a ULID |

**Summaries**: as `DeleteOilPatternSummary`. Give every response with a body its type, and never put a real name in an example.

### Tournament squads (shared with #367)

*Added 2026-12-24, while planning Phase 2.* The fines page needs a tournament's squads at every status, to say which squad a fine was given or paid on. The public lane list (`GET /tournaments/{id}/lane-assignments`) is empty once a tournament ends, and a complete tournament still takes new fines.

The plan for #367 (not on this branch, and not needed here) has the same route: `GET /tournaments/{id}/squads`, public, not cached, ID and start time, in bowling order, at every status. **Neither ticket waits for the other: whichever branch merges first brings it in.** Build it as its own commit, so the second branch can drop that commit when it takes in the base branch. Before starting this part, check `src/Neba.Api/Features/Tournaments/ListSquads/` on the base branch. If it exists, use it, skip this section and change the names below to match.

`src/Neba.Api.Contracts/Tournaments/ListSquads/SquadResponse.cs`

```csharp
/// <summary>One squad of a tournament.</summary>
public sealed record SquadResponse
{
    /// <summary>The squad's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2Y</example>
    public required string SquadId { get; init; }

    /// <summary>When the squad starts, with the offset of Eastern time on that day.</summary>
    /// <example>2027-01-09T09:00:00-05:00</example>
    public required DateTimeOffset StartsAt { get; init; }
}
```

`ITournamentsApi.cs`

```csharp
/// <summary>Gets the tournament's squads in the order they bowl, also after it ends.</summary>
[Get("/tournaments/{tournamentId}/squads")]
Task<IApiResponse<CollectionResponse<SquadResponse>>> ListSquadsAsync(string tournamentId, CancellationToken cancellationToken = default);
```

`src/Neba.Api/Features/Tournaments/ListSquads/`: endpoint, summary, request, validator, query, handler and DTO. Copy `ListLaneAssignments`: the same group, version set, `AllowAnonymous()`, `TournamentPagePolicy` rate limit, `Public` tag and error handling. The route is `{id}/squads` and the name `ListSquads`.

```csharp
internal sealed class ListSquadsQueryHandler(AppDbContext appDbContext)
    : IQueryHandler<ListSquadsQuery, ErrorOr<IReadOnlyCollection<SquadDto>>>
{
    public async Task<ErrorOr<IReadOnlyCollection<SquadDto>>> HandleAsync(
        ListSquadsQuery query, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.Tournaments
            .AsNoTracking()
            .Where(tournament => tournament.Id == query.Id)
            .Select(tournament => new
            {
                Squads = tournament.Squads.Select(squad => new { squad.Id, squad.BowlingDateTimeUtc }).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (tournament is null)
        {
            return TournamentErrors.TournamentNotFound(query.Id);
        }

        IReadOnlyCollection<SquadDto> squads =
        [
            .. tournament.Squads
                .OrderBy(squad => squad.BowlingDateTimeUtc)
                .Select(squad => new SquadDto
                {
                    Id = squad.Id,
                    StartsAt = TimeZoneInfo.ConvertTime(squad.BowlingDateTimeUtc, EasternTimeZone.Instance)
                })
        ];

        return squads.ToErrorOr();
    }
}
```

Tests: order, a tournament with no squads, each status, an unknown tournament (404), and 200 with no sign-in. Factories for `SquadDto` and `SquadResponse`.

### Tests

Factories in `tests/Neba.TestFactory/Fines/`:

```csharp
public static class FineTemplateFactory
{
    public const string ValidName = "Improper shirt";
    public const string ValidDescription = "A shirt with no name.";
    public const decimal ValidDefaultAmount = 10m;

    public static FineTemplate Create(string? name = null, string? description = null, decimal? defaultAmount = null, bool isRetired = false);
    public static IReadOnlyCollection<FineTemplate> Bogus(int count, int? seed = null);   // unique names from UniquePool
}

internal static class FineTournamentFactsFactory
{
    // Defaults: Scheduled, 2027-01-09 to 2027-01-10, one squad.
    public static FineTournamentFacts Create(TournamentId? id = null, TournamentStatus? status = null, DateOnly? startDate = null, DateOnly? endDate = null, IReadOnlyCollection<SquadId>? squadIds = null);
}

public static class BowlerFineFactory
{
    // Goes through Give, then RecordPayment or Waive when asked, so no invalid state can be built.
    // The bowler, template and tournaments must be saved first, as with RegistrationFactory.
    // The rules need tournament dates, squads and today. Each method builds its facts with FineTournamentFactsFactory,
    // adds the squad it was passed, and uses 2027-01-10, the last day, for today and for a missing paidOn.
    public static BowlerFine Create(BowlerId? bowlerId = null, FineTemplate? template = null, decimal? amount = null, string? note = null, TournamentId? givenTournamentId = null, SquadId? givenSquadId = null);
    public static BowlerFine CreatePaid(BowlerFine? fine = null, DateOnly? paidOn = null, TournamentId? tournamentId = null, SquadId? squadId = null);
    public static BowlerFine CreateWaived(BowlerFine? fine = null, string? reason = null);
    public static IReadOnlyCollection<BowlerFine> Bogus(int count, int? seed = null);
}
```

Plus `Create` and `Bogus` for each DTO, response and request, made with `test-factory-generator`.

| Test class | Kind | Covers |
| --- | --- | --- |
| `Domain/FineTemplateTests` | Unit | Each validation; trimming; retire and bring back; delete refused once given |
| `Domain/FineTournamentFactsTests` | Unit | A theory over every status, before, on and after the start date, for fines and for payments |
| `Domain/BowlerFineTests` | Unit | Give: each refusal, and the copied name and amount. Change: keeps the old name for the same template, takes the new one for another, keeps a retired template, refuses to move to one. Pay: each date limit at its edge, squad and finals and no tournament. Undo: refused at Completed, allowed at Truncated, Cancelled and with no tournament. Waive. Each action refused on a paid and on a waived fine |
| `*/{UseCase}CommandHandlerTests` | Integration | Success, not found, stale version, a change between the read and the save (`BeforeSaveInterceptor`) |
| `CreateFineTemplate`, `UpdateFineTemplate` handlers | Integration | A name that differs only by case is a 409 |
| `GiveFine` handler | Integration | An 11 PM Eastern moment counts as that day, not the next |
| `ListTournamentFines` handler | Integration | Given here, paid here, both (once); not another tournament's |
| `ListOutstandingFines` handler | Integration | Reserved and paid registrations both count; a bowler in two squads gives one row; a paid or waived fine is left out; so is one given at a tournament that started after this one ended |
| `ListRegisteredBowlers` handler | Integration | One row for a bowler in two squads; no deceased bowler |
| `ListFines` handler | Integration | Given in December and paid in January shows in both years; an old unpaid one shows in any year; an old paid one does not; filter and paging |
| `DeleteTournamentCommandHandlerTests` | Integration | Refused with a fine given there, and with one paid there |
| `BowlerFineConfigurationTests` | Integration | Round trip; each check constraint; deleting a bowler, squad, template or tournament with a fine is refused |
| `AddFinesMigrationTests` | Integration | Column order, the four rows with their IDs, the index ignoring case, and `Down` |
| Endpoint, validator and summary tests | Unit | One set for each use case, snapshots with a fixed seed |
| Authorization tests | Integration | 401, 403 and success for each of the 15 endpoints |

Existing tests to update: `BowlerForeignKeyInventoryTests` (`bowler_fines.bowler_id`), `AuditClassificationInventoryTests` (note and waive reason show as private), `SecurityRoleSeederTests`, and any OpenAPI snapshot.

`AppDbContextFixture.ResetAsync` empties `fine_templates`, so only the migration test may rely on the four starting rows. Do not add the table to `TablesToIgnore`: other tests write to it.

### Docs

- `docs/policies/README.md`: nine rows.
- `docs/learnings/backend.md`, "Deceased bowlers": two rows. `ListRegisteredBowlers` leaves them out, and `GiveFine` refuses them with 422 `BowlerFine.Bowler.NotSelectable`.
- `docs/help/delete-tournament.md`: a tournament with fines given or paid at it cannot be deleted.
- `docs/ubiquitous-language.md`: Fine Template, Bowler Fine, Fine Status.
- `docs/design/tournament-portal/README.md`: correct D-75 (four starting fines) and D-77 (a complete tournament takes new fines), and add decisions for new fines at a truncated tournament, no fines before the start date, the picker, and the permission names.
- `docs/go-live/v1.6.0.md`: tell Webmasters, Managers and Tournament Directors to sign in again to get the fines permissions.

### Left to other tickets

- #318 reads paid fines by tournament with its own query: `PaidTournamentId` for the tournament, `PaidSquadId` for the squad, and no squad means the finals.
- #374 suggests fines for no-shows. Stopping a bowler who owes from entering comes with check-in on the website.

### Not checked

- Whether EF translates `BowlerFineDto.Version` (`xmin`) and `StartDate.Year` inside these projections. Oil patterns read `xmin` and `YearlyEarningsReader` uses `.Year`, so it should.
- How `UniqueConstraintException` reports an index EF does not know about. The handlers do not read its property names for that reason.

## Phase 2: UI

*Code draft, confirmed 2026-12-24.* Nothing here has been compiled or run.

Three pages, all `InteractiveServer` with no prerender, each with a `<PageTitle>`. Paths are under `src/Neba.Website.Server/`, and each folder is its own namespace.

Rules for every file:
- Public components take only public types as parameters, so the small records below are public.
- A dialog is on the page only while it is open. Opening makes a new one, so there is nothing to reset.
- A page sends each save without its own cancellation token, so leaving the page does not stop a save halfway.
- `OnSaveAsync` is a `Func`, not an `EventCallback`, because the dialog needs the answer. Blazor does not redraw the owner of a `Func`, so each owner calls `StateHasChanged` itself.

### Shared pieces (`Fines/`)

`FineDisplay.cs`

```csharp
using System.Globalization;

using Humanizer;

using Neba.Api.Contracts.Fines;

namespace Neba.Website.Server.Fines;

/// <summary>Text both portals use for a fine.</summary>
internal static class FineDisplay
{
    private const NumberStyles AmountStyles =
        NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowDecimalPoint;

    /// <summary>Always cents: "$10.00".</summary>
    public static string Money(decimal amount) => amount.ToString("C2", DisplayCulture.English);

    /// <summary>What an amount field starts with: "10.00".</summary>
    public static string AmountText(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>"January 16, 2027".</summary>
    public static string Date(DateOnly date) => date.ToString("MMMM d, yyyy", DisplayCulture.English);

    /// <summary>"4 fines".</summary>
    public static string Count(int fines) => "fine".ToQuantity(fines, "N0", DisplayCulture.English);

    /// <summary>The API's rule for an amount: above zero, whole cents, at most the limit.</summary>
    public static bool TryParseAmount(string? text, out decimal amount, out string? problem)
    {
        problem = null;

        if (!decimal.TryParse(text, AmountStyles, CultureInfo.InvariantCulture, out amount))
        {
            problem = "Enter an amount, like 10.00.";
        }
        else if (amount <= 0m)
        {
            problem = "Enter an amount above $0.00.";
        }
        else if (amount > FineLimits.MaxAmount)
        {
            problem = "The most you can enter is " + Money(FineLimits.MaxAmount) + ".";
        }
        else if (decimal.Round(amount, 2) != amount)
        {
            problem = "Use whole cents, like 10.00.";
        }

        return problem is null;
    }
}
```

`FineSaveProblem.cs`

```csharp
using ErrorOr;

using Neba.Website.Server.Services;

namespace Neba.Website.Server.Fines;

/// <summary>What a dialog says after a failed save, and what the person can do next.</summary>
/// <param name="Message">Why it failed.</param>
/// <param name="CanReload">The page may be out of date, so the dialog offers Reload.</param>
/// <param name="CanSaveAgain">False when a second save could repeat the first.</param>
public sealed record FineSaveProblem(string Message, bool CanReload, bool CanSaveAgain)
{
    internal static FineSaveProblem From(Error error)
        => error.Type switch
        {
            ErrorType.Validation => new(error.Description, CanReload: false, CanSaveAgain: true),

            // A 409 means something changed after the page loaded, and the API's text says what. A name that is already in
            // the loaded list never gets this far: FineTemplateModal refuses it first.
            ErrorType.Conflict => new(error.Description, CanReload: true, CanSaveAgain: true),
            ErrorType.NotFound => new("This is no longer there. Reload to see what changed.", CanReload: true, CanSaveAgain: false),
            _ when error.IsPermissionRefusal => new("You do not have permission to do this.", CanReload: false, CanSaveAgain: true),
            _ when error.IsTooManyRequests => new(error.Description, CanReload: false, CanSaveAgain: true),

            // No answer. The same fine can be given twice, so a second try could charge the bowler twice.
            _ => new("This may or may not have been saved. Reload and check the list.", CanReload: true, CanSaveAgain: false),
        };
}
```

`FineSaveAlert.razor`

```razor
@if (Problem is not null)
{
    <div class="fine-save-alert" role="alert">
        <p>@Problem.Message</p>
        @if (Problem.CanReload)
        {
            <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="OnReload">Reload</button>
        }
    </div>
}

@code {
    [Parameter, EditorRequired]
    public FineSaveProblem? Problem { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnReload { get; set; }
}
```

```css
.fine-save-alert { margin-bottom: 1rem; padding: 0.625rem 0.875rem; border: 1px solid #eab4b4; border-left: 4px solid #b00608; border-radius: var(--neba-radius); background: #fdf5f5; font-size: 0.875rem; }
.fine-save-alert p { margin: 0; }
.fine-save-alert .neba-btn { margin-top: 0.5rem; }
```

`FineDialog.razor`: the frame of the four form dialogs. It owns the unsaved input guard, the busy state and the failed save.

```razor
@using ErrorOr

<DirtyFormGuard IsDirty="@IsDirty" />

<ConfirmActionModal IsOpen="@_isDiscardOpen"
                    Title="Discard unsaved changes?"
                    Message="You have unsaved changes. If you close this dialog now, they will be lost."
                    ConfirmLabel="Discard"
                    CancelLabel="Keep Editing"
                    OnConfirm="OnClose"
                    OnCancel="@(() => _isDiscardOpen = false)" />

<NebaModal IsOpen="true" OnClose="RequestCloseAsync" Title="@Title" MaxWidth="500px" CompactSize="true"
           FocusFirstField="@FocusFirstField">
    <ChildContent>
        <FineSaveAlert Problem="@_problem" OnReload="OnReload" />
        @ChildContent
    </ChildContent>
    <FooterContent>
        <div class="flex justify-end gap-2">
            <button type="button" class="neba-btn neba-btn-secondary" disabled="@_isBusy" @onclick="RequestCloseAsync">Cancel</button>
            <button type="button" class="neba-btn neba-btn-primary fine-dialog-save" disabled="@(!MaySave)" @onclick="SaveAsync">
                @(_isBusy ? "Saving..." : SaveLabel)
            </button>
        </div>
    </FooterContent>
</NebaModal>

@code {
    private FineSaveProblem? _problem;
    private bool _isBusy;
    private bool _isDiscardOpen;

    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string SaveLabel { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public bool IsDirty { get; set; }

    /// <summary>False while the form is still loading what it needs.</summary>
    [Parameter]
    public bool IsReady { get; set; } = true;

    /// <summary>See <see cref="NebaModal.FocusFirstField"/>.</summary>
    [Parameter]
    public bool FocusFirstField { get; set; } = true;

    /// <summary>Checks the form and saves it. Null means the form found a mistake and sent nothing.</summary>
    [Parameter, EditorRequired]
    public Func<Task<ErrorOr<Success>?>> OnSaveAsync { get; set; } = default!;

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    /// <summary>Closes the dialog and loads the page's lists again.</summary>
    [Parameter, EditorRequired]
    public EventCallback OnReload { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    private bool MaySave => IsReady && !_isBusy && _problem is not { CanSaveAgain: false };

    private async Task SaveAsync()
    {
        if (!MaySave)
        {
            return;
        }

        _isBusy = true;
        _problem = null;

        var result = await OnSaveAsync();

        _isBusy = false;

        if (result is { IsError: true } failed)
        {
            _problem = FineSaveProblem.From(failed.FirstError);
        }
    }

    private Task RequestCloseAsync()
    {
        if (_isBusy)
        {
            return Task.CompletedTask;
        }

        // The save may have worked, so the lists behind the dialog cannot be trusted.
        if (_problem is { CanSaveAgain: false })
        {
            return OnReload.InvokeAsync();
        }

        if (IsDirty)
        {
            _isDiscardOpen = true;
            return Task.CompletedTask;
        }

        return OnClose.InvokeAsync();
    }
}
```

`ConfirmFineModal.razor`: delete and undo, in both portals.

```razor
@using ErrorOr

<ConfirmActionModal IsOpen="true"
                    Title="@Title"
                    Message="@Message"
                    ConfirmLabel="@ConfirmLabel"
                    BusyLabel="Saving..."
                    ConfirmButtonClass="@ConfirmButtonClass"
                    IsBusy="@_isBusy"
                    ConfirmDisabled="@(_problem is { CanSaveAgain: false })"
                    OnConfirm="ConfirmAsync"
                    OnCancel="CancelAsync">
    <FineSaveAlert Problem="@_problem" OnReload="OnReload" />
</ConfirmActionModal>

@code {
    private FineSaveProblem? _problem;
    private bool _isBusy;

    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string Message { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string ConfirmLabel { get; set; } = string.Empty;

    [Parameter]
    public string ConfirmButtonClass { get; set; } = "neba-btn-danger";

    [Parameter, EditorRequired]
    public Func<Task<ErrorOr<Success>>> OnConfirmAsync { get; set; } = default!;

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    /// <summary>Closes the dialog and loads the page's lists again.</summary>
    [Parameter, EditorRequired]
    public EventCallback OnReload { get; set; }

    private async Task ConfirmAsync()
    {
        _isBusy = true;
        _problem = null;

        var result = await OnConfirmAsync();

        _isBusy = false;

        if (result.IsError)
        {
            _problem = FineSaveProblem.From(result.FirstError);
        }
    }

    private Task CancelAsync()
    {
        if (_isBusy)
        {
            return Task.CompletedTask;
        }

        return _problem is { CanSaveAgain: false } ? OnReload.InvokeAsync() : OnClose.InvokeAsync();
    }
}
```

`FineField.razor`: a label, the input, a hint and the mistake.

```razor
<div class="fine-field">
    <FormLabel TValue="string" TargetId="@InputId" Required="@Required">@Label</FormLabel>
    @ChildContent
    @if (Hint is not null)
    {
        <p id="@(InputId + "-hint")" class="fine-field-hint">@Hint</p>
    }
    @if (Problem is not null)
    {
        <p id="@(InputId + "-problem")" class="fine-field-problem validation-message" role="alert">@Problem</p>
    }
</div>

@code {
    [Parameter, EditorRequired]
    public string InputId { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    public bool Required { get; set; }

    [Parameter]
    public string? Hint { get; set; }

    [Parameter]
    public string? Problem { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>The input's <c>aria-describedby</c>: only what is on the page now.</summary>
    internal static string? DescribedBy(string inputId, string? hint, string? problem)
    {
        var ids = string.Join(' ', new[] { hint is null ? null : inputId + "-hint", problem is null ? null : inputId + "-problem" }
            .Where(id => id is not null));

        return ids.Length == 0 ? null : ids;
    }
}
```

```css
.fine-field { margin-bottom: 1rem; }
.fine-field-hint { margin: 0.25rem 0 0; color: var(--neba-gray-600); font-size: 0.8125rem; }
.fine-field-problem { margin: 0.25rem 0 0; font-size: 0.8125rem; }
```

`FineAmountField.razor`

```razor
<FineField InputId="@Id" Label="@Label" Required="true" Hint="@Hint" Problem="@Problem">
    <div class="fine-money">
        <span class="fine-money-sign" aria-hidden="true">$</span>
        <input id="@Id" class="neba-input fine-money-input" type="text" inputmode="decimal" autocomplete="off" maxlength="10"
               aria-invalid="@(Problem is null ? null : "true")" aria-describedby="@FineField.DescribedBy(Id, Hint, Problem)"
               @bind:get="Text" @bind:set="TextChanged.InvokeAsync" @bind:event="oninput" />
    </div>
</FineField>

@code {
    [Parameter, EditorRequired]
    public string Id { get; set; } = string.Empty;

    [Parameter]
    public string Label { get; set; } = "Amount";

    [Parameter, EditorRequired]
    public string Text { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public EventCallback<string> TextChanged { get; set; }

    [Parameter]
    public string? Hint { get; set; }

    [Parameter]
    public string? Problem { get; set; }
}
```

```css
.fine-money { position: relative; max-width: 9rem; }
.fine-money-sign { position: absolute; top: 0.5rem; left: 0.75rem; color: var(--neba-gray-600); pointer-events: none; }
/* Two classes, to win over .neba-input's own padding in neba_theme.css. */
.fine-money .fine-money-input { padding-left: 1.625rem; }
```

`FineSummary.razor`: which fine a dialog is about.

```razor
@using Neba.Api.Contracts.Fines

<div class="fine-summary">
    <strong>@Fine.BowlerName</strong>
    <span class="fine-summary-name">@(ShowTournament ? Fine.Name + ", " + Fine.GivenTournamentName : Fine.Name)</span>
    <span class="fine-summary-amount">@FineDisplay.Money(Fine.Amount)</span>
</div>

@code {
    [Parameter, EditorRequired]
    public BowlerFineResponse Fine { get; set; } = default!;

    /// <summary>Whether to name the tournament where it was given.</summary>
    [Parameter]
    public bool ShowTournament { get; set; }
}
```

```css
.fine-summary { display: grid; grid-template-columns: minmax(0, 1fr) auto; margin-bottom: 1.125rem; padding-bottom: 1rem; border-bottom: 1px solid var(--neba-border); }
.fine-summary-name { grid-row: 2; color: var(--neba-gray-600); font-size: 0.875rem; }
.fine-summary-amount { grid-area: 1 / 2 / span 2; align-self: center; font: 700 1.375rem/1.4 var(--neba-font-display); font-variant-numeric: tabular-nums; }
```

`FineSection.razor`: a heading, a line about the list, and one reason for every button that is off.

```razor
<section class="fine-section" aria-labelledby="@_headingId">
    <div class="fine-section-head">
        <h2 id="@_headingId">@Title</h2>
        @if (Summary is not null)
        {
            <span id="@SummaryId" class="fine-section-summary">@Summary</span>
        }
    </div>
    @if (Reason is not null)
    {
        <p id="@ReasonId" class="fine-section-reason">@Reason</p>
    }
    @ChildContent
</section>

@code {
    private readonly string _headingId = "fines-" + Guid.NewGuid().ToString("N");

    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter]
    public string? Summary { get; set; }

    [Parameter]
    public string? SummaryId { get; set; }

    /// <summary>Why buttons in this list are off. They point at it with <see cref="ReasonId"/>.</summary>
    [Parameter]
    public RenderFragment? Reason { get; set; }

    [Parameter]
    public string? ReasonId { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }
}
```

```css
.fine-section + .fine-section { margin-top: 2.25rem; }
.fine-section-head { display: flex; flex-wrap: wrap; gap: 0.25rem 0.875rem; align-items: baseline; margin-bottom: 0.625rem; }
.fine-section-head h2 { margin: 0; font: 700 1.0625rem/1.25 var(--neba-font-display); }
.fine-section-summary { color: var(--neba-text-muted); font-size: 0.875rem; }
.fine-section-reason { margin: 0 0 0.625rem; color: #b45309; font-size: 0.875rem; }
```

`FineRow.razor`: one row, with the amount in its own column so the money lines up.

```razor
<li class="fine-row @(IsChanged ? "fine-row-changed" : null)">
    <div class="fine-row-title">@Title</div>
    <div class="fine-row-detail">@ChildContent</div>
    <div class="fine-row-amount">@FineDisplay.Money(Amount)</div>
    <div class="fine-row-actions">@Actions</div>
</li>

@code {
    [Parameter, EditorRequired]
    public string Title { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public decimal Amount { get; set; }

    /// <summary>The last save changed this row, so it lights up once.</summary>
    [Parameter]
    public bool IsChanged { get; set; }

    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    [Parameter]
    public RenderFragment? Actions { get; set; }
}
```

```css
.fine-row { display: grid; grid-template-columns: minmax(0, 0.8fr) minmax(0, 1.4fr) 4.75rem 18.75rem; gap: 0.25rem 1.25rem; align-items: start; padding: 0.875rem 1.125rem; }
.fine-row + .fine-row { border-top: 1px solid var(--neba-border); }
.fine-row-title { font-weight: 600; }
.fine-row-detail ::deep strong { font-weight: 600; }
.fine-row-detail ::deep span { display: block; color: var(--neba-gray-600); font-size: 0.875rem; }
.fine-row-amount { font: 700 1.0625rem/1.4 var(--neba-font-display); font-variant-numeric: tabular-nums; text-align: right; }
.fine-row-actions { display: flex; flex-wrap: wrap; gap: 0.375rem 0.25rem; align-items: center; justify-content: flex-end; margin-top: -0.1875rem; }
.fine-row-changed { animation: fine-row-changed 1.6s ease-out; }
@keyframes fine-row-changed { from { background: #f7e7c2; } to { background: transparent; } }
@media (max-width: 900px) {
    .fine-row { grid-template-columns: minmax(0, 1fr) auto; }
    .fine-row-amount { grid-area: 1 / 2; }
    .fine-row-detail, .fine-row-actions { grid-column: 1 / -1; }
    .fine-row-actions { justify-content: flex-start; margin: 0 0 0 -0.125rem; }
}
@media (max-width: 767px) { .fine-row { padding: 0.875rem; } .fine-row-actions { margin-top: 0.375rem; } }
@media (prefers-reduced-motion: reduce) { .fine-row-changed { animation: none; } }
```

`FineButton.razor` and `FineButtonLook.cs`

```razor
<button type="button" class="@CssClass" aria-disabled="@(ReasonId is null ? null : "true")" aria-describedby="@ReasonId"
        @onclick="ClickAsync">@Text<span class="sr-only">@(" " + About)</span></button>

@code {
    [Parameter, EditorRequired]
    public string Text { get; set; } = string.Empty;

    /// <summary>What the button acts on, for a screen reader: "Pell, Marcus, Improper shirt".</summary>
    [Parameter, EditorRequired]
    public string About { get; set; } = string.Empty;

    [Parameter]
    public FineButtonLook Look { get; set; }

    /// <summary>The ID of the text that says why the button is off; null when it is on.</summary>
    [Parameter]
    public string? ReasonId { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnClick { get; set; }

    private string CssClass
        => (Look switch
        {
            FineButtonLook.Primary => "fine-button neba-btn neba-btn-sm neba-btn-primary",
            FineButtonLook.Danger => "fine-button fine-button-link fine-button-danger",
            _ => "fine-button fine-button-link",
        }) + (ReasonId is null ? null : " fine-button-off");

    // aria-disabled and not disabled, as in BlockableButton: a disabled button takes no focus, so a keyboard or screen
    // reader user would never hear the reason.
    private Task ClickAsync() => ReasonId is null ? OnClick.InvokeAsync() : Task.CompletedTask;
}
```

```csharp
namespace Neba.Website.Server.Fines;

/// <summary>How a <see cref="FineButton"/> looks.</summary>
public enum FineButtonLook
{
    Link,
    Primary,
    Danger,
}
```

```css
.fine-button-link { padding: 0.25rem 0.5rem; border: 0; border-radius: var(--neba-radius); background: none; color: var(--neba-blue-700); font-size: 0.875rem; font-weight: 500; cursor: pointer; }
.fine-button-link:hover { background: #eef0fb; }
.fine-button-danger { color: #b00608; }
.fine-button-danger:hover { background: #fbe6e6; }
.fine-button-link.fine-button-off, .fine-button-link.fine-button-off:hover { background: none; color: var(--neba-text-muted); cursor: not-allowed; }
/* Three classes, to win over .neba-btn-primary's :hover rule in neba_theme.css. */
.fine-button.neba-btn.fine-button-off, .fine-button.neba-btn.fine-button-off:hover { background: var(--neba-surface-highest); color: var(--neba-gray-600); box-shadow: none; transform: none; cursor: not-allowed; }
@media (max-width: 767px) { .fine-button { min-height: 2.25rem; } }
```

`FinePaymentEntry.cs`

```csharp
namespace Neba.Website.Server.Fines;

/// <summary>What staff entered in <see cref="MarkFinePaidModal"/>.</summary>
/// <param name="PaidOn">The date paid.</param>
/// <param name="SquadId">The squad; null for the finals, and for a payment between tournaments.</param>
public sealed record FinePaymentEntry(DateOnly PaidOn, string? SquadId);
```

`MarkFinePaidModal.razor`

```razor
@using ErrorOr
@using Neba.Api.Contracts.Fines
@using Neba.Website.Server.Tournaments.Portal

@* The first text box is the month, and the date is already filled in. Focus stays on the dialog, so Tab goes to the squads. *@
<FineDialog Title="Mark paid" SaveLabel="Mark paid" IsDirty="@_isDirty" FocusFirstField="false"
            OnSaveAsync="SaveAsync" OnClose="OnClose" OnReload="OnReload">
    <FineSummary Fine="@Fine" ShowTournament="@ShowTournament" />

    @if (Squads is null)
    {
        <p class="paid-note">For a payment between tournaments. Mark one made at a tournament on that tournament's fines page.</p>
    }
    else
    {
        <fieldset class="paid-squads" aria-describedby="@(_squadProblem is null ? null : "fine-paid-squad-problem")">
            <legend>Paid on <span class="paid-required">(required)</span></legend>
            @foreach (var squad in Squads)
            {
                <label class="paid-choice" @key="squad.Id">
                    <input type="radio" name="fine-paid-squad" value="@squad.Id" checked="@(_choice == squad.Id)"
                           @onchange="@(() => Choose(squad.Id, DateOnly.FromDateTime(squad.StartsAt)))" />
                    <b>@squad.Name</b> @squad.When
                </label>
            }
            <label class="paid-choice">
                <input type="radio" name="fine-paid-squad" value="@Finals" checked="@(_choice == Finals)"
                       @onchange="@(() => Choose(Finals, StartingDate))" />
                <b>Finals</b>
            </label>
            @if (_squadProblem is not null)
            {
                <p id="fine-paid-squad-problem" class="paid-problem validation-message" role="alert">@_squadProblem</p>
            }
        </fieldset>
    }

    <FineField InputId="fine-paid-on" Label="Date paid" Required="true" Problem="@_dateProblem">
        <div class="paid-date">
            <NebaDateInput id="fine-paid-on" aria-describedby="@FineField.DescribedBy("fine-paid-on", null, _dateProblem)"
                           @bind-Value="_paidOn" @bind-Value:after="MarkDirty" />
        </div>
    </FineField>
</FineDialog>

@code {
    private const string Finals = "finals";

    private string? _choice;
    private DateOnly? _paidOn;
    private string? _squadProblem;
    private string? _dateProblem;
    private bool _isDirty;

    [Parameter, EditorRequired]
    public BowlerFineResponse Fine { get; set; } = default!;

    [Parameter]
    public bool ShowTournament { get; set; }

    /// <summary>The tournament's squads, or null for a payment between tournaments.</summary>
    [Parameter]
    public IReadOnlyList<PortalSquad>? Squads { get; set; }

    /// <summary>The date to start with: for Finals when there are squads, otherwise as soon as the dialog opens.</summary>
    [Parameter, EditorRequired]
    public DateOnly StartingDate { get; set; }

    [Parameter, EditorRequired]
    public Func<FinePaymentEntry, Task<ErrorOr<Success>>> OnSaveAsync { get; set; } = default!;

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnReload { get; set; }

    protected override void OnInitialized() => _paidOn = Squads is null ? StartingDate : null;

    private void MarkDirty() => _isDirty = true;

    private void Choose(string choice, DateOnly date)
    {
        _choice = choice;
        _paidOn = date;
        _squadProblem = null;
        _dateProblem = null;
        MarkDirty();
    }

    private async Task<ErrorOr<Success>?> SaveAsync()
    {
        _squadProblem = Squads is not null && _choice is null ? "Choose a squad or Finals." : null;
        _dateProblem = _paidOn is null ? "Enter the date paid." : null;
        StateHasChanged();

        if (_squadProblem is not null || _paidOn is not { } paidOn)
        {
            return null;
        }

        return await OnSaveAsync(new(paidOn, (_choice is null or Finals) ? null : _choice));
    }
}
```

```css
.paid-note { margin: 0 0 1rem; }
.paid-squads { min-width: 0; margin: 0 0 1rem; padding: 0; border: 0; }
.paid-squads legend { margin-bottom: 0.25rem; font-size: 0.875rem; font-weight: 500; }
.paid-required { color: var(--neba-gray-600); font-weight: 400; }
.paid-choice { display: flex; gap: 0.625rem; align-items: center; padding: 0.5625rem 0.75rem; border: 1px solid var(--neba-border); cursor: pointer; }
.paid-choice + .paid-choice { border-top: 0; }
.paid-choice:first-of-type { border-radius: var(--neba-radius) var(--neba-radius) 0 0; }
.paid-choice:last-of-type { border-radius: 0 0 var(--neba-radius) var(--neba-radius); }
.paid-choice:has(:checked) { background: #eef0fb; }
.paid-choice b { min-width: 4.25rem; font-weight: 600; }
.paid-problem { margin: 0.25rem 0 0; font-size: 0.8125rem; }
.paid-date { max-width: 12rem; }
```

### Tournament Portal (`Tournaments/Portal/`)

`PortalSquad.cs`: add the mapping from the API. If #367 is already on the base branch, use its mapping instead.

```csharp
/// <summary>The API's squads, numbered in the order they bowl.</summary>
internal static IReadOnlyList<PortalSquad> ListFrom(IEnumerable<SquadResponse> squads)
    // StartsAt carries Eastern time's offset, so its DateTime is the time on the bowling center's clock.
    => [.. squads.Select((squad, index) => new PortalSquad { Id = squad.SquadId, Number = index + 1, StartsAt = squad.StartsAt.DateTime })];
```

`Fines/TournamentFineRules.cs`

```csharp
using System.Globalization;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>
/// Why a tournament's state blocks an action on this page, or null when it does not. The API decides again on each save.
/// </summary>
internal sealed record TournamentFineRules
{
    private const string Completed = "Completed";
    private const string Cancelled = "Cancelled";

    public string? WhyNoGive { get; private init; }

    public string? WhyNoPay { get; private init; }

    public string? WhyNoUndo { get; private init; }

    /// <summary>Payments here have closed for good, so later ones go in the Management Portal.</summary>
    public bool PaysInManagement { get; private init; }

    /// <param name="status">The tournament's status name.</param>
    /// <param name="startDate">Its first day.</param>
    /// <param name="today">Today in Eastern time.</param>
    public static TournamentFineRules For(string status, DateOnly startDate, DateOnly today)
        => status switch
        {
            Completed => new()
            {
                WhyNoPay = "This tournament is complete, so payments here are closed.",
                WhyNoUndo = "This tournament is complete, so its payments can't be undone.",
                PaysInManagement = true,
            },
            Cancelled => new()
            {
                WhyNoGive = "This tournament was cancelled.",
                WhyNoPay = "This tournament was cancelled, so no fines can be paid here.",
            },
            _ when today < startDate => new()
            {
                WhyNoGive = "Fines can be given from " + FirstDay(startDate) + ", the first day.",
                WhyNoPay = "Fines can be paid here from " + FirstDay(startDate) + ", the first day.",
            },
            _ => new(),
        };

    private static string FirstDay(DateOnly date) => date.ToString("MMMM d", CultureInfo.InvariantCulture);
}
```

`Fines/TournamentFineLists.cs`

```csharp
using Neba.Api.Contracts.Fines;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>The page's two lists, each by bowler and then in the order the fines were given.</summary>
internal sealed record TournamentFineLists(IReadOnlyList<BowlerFineResponse> Unpaid, IReadOnlyList<BowlerFineResponse> Settled)
{
    /// <param name="here">Fines given or paid at the tournament.</param>
    /// <param name="outstanding">Unpaid fines of the bowlers registered in it, from any tournament.</param>
    public static TournamentFineLists From(
        IEnumerable<BowlerFineResponse> here, IEnumerable<BowlerFineResponse> outstanding)
    {
        // An unpaid fine given here to a bowler registered here is in both.
        var fines = here.Concat(outstanding)
            .DistinctBy(fine => fine.Id)
            .OrderBy(fine => fine.BowlerName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(fine => fine.Id, StringComparer.Ordinal)
            .ToLookup(fine => fine.Status == FineStatusValues.Unpaid);

        return new([.. fines[true]], [.. fines[false]]);
    }

    public decimal UnpaidTotal => Unpaid.Sum(fine => fine.Amount);

    public decimal PaidAt(string tournamentId)
        => Settled.Where(fine => fine.Status == FineStatusValues.Paid && fine.PaidTournamentId == tournamentId).Sum(fine => fine.Amount);
}
```

`Fines/TournamentFineText.cs`

```csharp
using Neba.Api.Contracts.Fines;
using Neba.Website.Server.Fines;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>Where a fine was given and how it was settled, as one tournament's page says it.</summary>
internal static class TournamentFineText
{
    /// <summary>"Given on Squad 1, Saturday, 10:00 AM", "Given here" or "Given at Fall Classic, October 10, 2026".</summary>
    public static string Given(BowlerFineResponse fine, string tournamentId, IReadOnlyList<PortalSquad> squads)
    {
        if (fine.GivenTournamentId != tournamentId)
        {
            return "Given at " + fine.GivenTournamentName + ", " + FineDisplay.Date(fine.GivenTournamentStartDate);
        }

        return squads.FirstOrDefault(squad => squad.Id == fine.GivenSquadId) is { } given
            ? "Given on " + given.Name + ", " + given.When
            : "Given here";
    }

    /// <summary>"Paid January 16, 2027, Squad 2", "Waived. The reason", or null while unpaid.</summary>
    public static string? Settled(BowlerFineResponse fine, string tournamentId, IReadOnlyList<PortalSquad> squads)
    {
        if (fine.Status == FineStatusValues.Waived)
        {
            return "Waived. " + fine.WaiveReason;
        }

        if (fine.PaidOn is not { } paidOn)
        {
            return null;
        }

        var paid = "Paid " + FineDisplay.Date(paidOn) + ", ";

        if (fine.PaidTournamentId is null)
        {
            return paid + "between tournaments";
        }

        return fine.PaidTournamentId == tournamentId
            ? paid + (squads.FirstOrDefault(squad => squad.Id == fine.PaidSquadId)?.Name ?? "Finals")
            : paid + "at " + fine.PaidTournamentName;
    }
}
```

`Fines/TournamentFines.razor` (replaces `Samples/FinesSample.razor`)

```razor
@page "/tournaments/{Id}/portal/fines"
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.Fines
@using Neba.Website.Server.Fines
@using Neba.Website.Server.Management
@using Neba.Website.Server.Management.Bowlers.Fines
@attribute [Authorize(Policy = TournamentAreas.FinesPolicy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Fines - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Fines" HelpDocName="tournament-fines">
    <Actions>
        @if (_mayGive && _rules is not null)
        {
            <BlockableButton BlockedReason="@_rules.WhyNoGive" OnClick="@(() => Open(DialogKind.Give))">Give a fine</BlockableButton>
        }
    </Actions>
</ManagementPageHeader>

@if (_hasFailed)
{
    <div class="mgmt-sheet mgmt-state" role="alert">
        <p>The fines could not be loaded.</p>
        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadAsync">Try again</button>
    </div>
}
else
{
    <DelayedSkeleton IsLoading="@(_lists is null)" Label="Loading fines">
        <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="6" /></div></Skeleton>
        <ChildContent>
            @if (_lists is not null && _rules is not null)
            {
                <FineSection Title="Unpaid" Summary="@UnpaidSummary" Reason="@PayReason" ReasonId="@PayReasonId">
                    @if (_lists.Unpaid.Count == 0)
                    {
                        <p class="mgmt-sheet fines-empty">Nobody registered here owes a fine.</p>
                    }
                    else
                    {
                        <ul class="mgmt-sheet fines-list">
                            @foreach (var fine in _lists.Unpaid)
                            {
                                <FineRow @key="fine.Id" Title="@fine.BowlerName" Amount="@fine.Amount" IsChanged="@(fine.Id == _changedId)">
                                    <ChildContent>@Detail(fine)</ChildContent>
                                    <Actions>
                                        @if (_mayRecordPayment)
                                        {
                                            <FineButton Text="Mark paid" About="@About(fine)" Look="FineButtonLook.Primary"
                                                        ReasonId="@(_rules.WhyNoPay is null ? null : PayReasonId)"
                                                        OnClick="@(() => Open(DialogKind.MarkPaid, fine))" />
                                        }
                                        @if (IsFromHere(fine))
                                        {
                                            if (_mayEdit)
                                            {
                                                <FineButton Text="Change" About="@About(fine)" OnClick="@(() => Open(DialogKind.Change, fine))" />
                                            }
                                            if (_mayWaive)
                                            {
                                                <FineButton Text="Waive" About="@About(fine)" OnClick="@(() => Open(DialogKind.Waive, fine))" />
                                            }
                                            if (_mayDelete)
                                            {
                                                <FineButton Text="Delete" About="@About(fine)" Look="FineButtonLook.Danger"
                                                            OnClick="@(() => Open(DialogKind.Delete, fine))" />
                                            }
                                        }
                                    </Actions>
                                </FineRow>
                            }
                        </ul>
                    }
                </FineSection>

                @if (_lists.Settled.Count > 0)
                {
                    <FineSection Title="Paid or waived" Summary="@(FineDisplay.Money(_lists.PaidAt(_tournamentId)) + " paid here")"
                                 Reason="@UndoReason" ReasonId="@UndoReasonId">
                        <ul class="mgmt-sheet fines-list">
                            @foreach (var fine in _lists.Settled)
                            {
                                <FineRow @key="fine.Id" Title="@fine.BowlerName" Amount="@fine.Amount" IsChanged="@(fine.Id == _changedId)">
                                    <ChildContent>@Detail(fine)</ChildContent>
                                    <Actions>
                                        @if (_mayRecordPayment && IsPaidHere(fine))
                                        {
                                            <FineButton Text="Undo payment" About="@About(fine)"
                                                        ReasonId="@(_rules.WhyNoUndo is null ? null : UndoReasonId)"
                                                        OnClick="@(() => Open(DialogKind.UndoPayment, fine))" />
                                        }
                                    </Actions>
                                </FineRow>
                            }
                        </ul>
                    </FineSection>
                }
            }
        </ChildContent>
    </DelayedSkeleton>
}

@if (_dialog is { Kind: DialogKind.Give })
{
    <FineFormModal TournamentId="@Id" Squads="@_squads" OnSaveAsync="GiveAsync" OnClose="CloseDialog" OnReload="ReloadAsync" />
}
else if (_dialog is { Fine: { } chosen } open)
{
    switch (open.Kind)
    {
        case DialogKind.Change:
            <FineFormModal Fine="@chosen" Squads="@_squads" OnSaveAsync="@(entry => ChangeAsync(chosen, entry))"
                           OnClose="CloseDialog" OnReload="ReloadAsync" />
            break;
        case DialogKind.MarkPaid:
            <MarkFinePaidModal Fine="@chosen" ShowTournament="@(!IsFromHere(chosen))" Squads="@_squads" StartingDate="@_finalsDate"
                               OnSaveAsync="@(entry => MarkPaidAsync(chosen, entry))" OnClose="CloseDialog" OnReload="ReloadAsync" />
            break;
        case DialogKind.Waive:
            <WaiveFineModal Fine="@chosen" OnSaveAsync="@(reason => WaiveAsync(chosen, reason))"
                            OnClose="CloseDialog" OnReload="ReloadAsync" />
            break;
        case DialogKind.Delete:
            <ConfirmFineModal Title="Delete this fine?" Message="@DeleteMessage(chosen)" ConfirmLabel="Delete fine"
                              OnConfirmAsync="@(() => DeleteAsync(chosen))" OnClose="CloseDialog" OnReload="ReloadAsync" />
            break;
        case DialogKind.UndoPayment:
            <ConfirmFineModal Title="Undo this payment?" Message="@UndoMessage(chosen)" ConfirmLabel="Undo payment"
                              ConfirmButtonClass="neba-btn-primary"
                              OnConfirmAsync="@(() => UndoAsync(chosen))" OnClose="CloseDialog" OnReload="ReloadAsync" />
            break;
    }
}

@code {
    private const string PayReasonId = "why-no-pay";
    private const string UndoReasonId = "why-no-undo";

    // A reason shows only when there are buttons for it to explain.
    private RenderFragment? PayReason
        => _rules?.WhyNoPay is not null && _mayRecordPayment && _lists is { Unpaid.Count: > 0 } ? PayReasonText : null;

    private RenderFragment? UndoReason
        => _rules?.WhyNoUndo is not null && _mayRecordPayment && _lists?.Settled.Any(IsPaidHere) == true ? UndoReasonText : null;

    private RenderFragment PayReasonText => @<text>
        @_rules?.WhyNoPay
        @if (_rules?.PaysInManagement == true)
        {
            <text> Mark later payments in the <a class="neba-link" href="@FinesModule.UnpaidHref">Management Portal</a>.</text>
        }
    </text>;

    private RenderFragment UndoReasonText => @<text>@_rules?.WhyNoUndo</text>;

    private RenderFragment Detail(BowlerFineResponse fine)
        => @<text>
            <strong>@fine.Name</strong>
            <span class="@(IsFromHere(fine) ? null : "fines-elsewhere")">@TournamentFineText.Given(fine, _tournamentId, _squads)</span>
            @if (fine.Note is not null)
            {
                <span>@fine.Note</span>
            }
            @if (TournamentFineText.Settled(fine, _tournamentId, _squads) is { } settled)
            {
                <span>@settled</span>
            }
        </text>;
}
```

`Fines/TournamentFines.razor.css`

```css
.fines-list { margin: 0; padding: 0; list-style: none; }
.fines-empty { margin: 0; padding: 1.5rem 1.125rem; color: var(--neba-gray-600); }
/* Three classes, to win over FineRow's grey for the other lines. */
.fines-list ::deep .fine-row-detail .fines-elsewhere { color: var(--neba-text); }
```

`Fines/TournamentFines.razor.cs`

```csharp
using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.EditFine;
using Neba.Api.Contracts.Fines.GiveFine;
using Neba.Api.Contracts.Fines.RecordFinePayment;
using Neba.Api.Contracts.Fines.WaiveFine;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Tournaments;
using Neba.Website.Server.Fines;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>One tournament's fines: what is owed, and what was paid or waived.</summary>
public sealed partial class TournamentFines : ComponentBase, IDisposable
{
    private const string ApiName = "Fines";

    private enum DialogKind { Give, Change, MarkPaid, Waive, Delete, UndoPayment }

    private sealed record OpenDialog(DialogKind Kind, BowlerFineResponse? Fine);

    private CancellationTokenSource? _work;
    private bool _isDisposed;

    private TournamentFineLists? _lists;
    private TournamentFineRules? _rules;
    private IReadOnlyList<PortalSquad> _squads = [];
    private DateOnly _finalsDate;

    // The API's own spelling. The address can hold the ID in another case, and the fines carry this one.
    private string _tournamentId = string.Empty;
    private bool _hasFailed;
    private OpenDialog? _dialog;
    private string? _changedId;

    private bool _mayGive;
    private bool _mayEdit;
    private bool _mayDelete;
    private bool _mayWaive;
    private bool _mayRecordPayment;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IFinesApi FinesApi { get; set; } = default!;
    [Inject] private ITournamentsApi TournamentsApi { get; set; } = default!;
    [Inject] private PortalTournamentLoader TournamentLoader { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    [CascadingParameter] private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The tournament's ID, from the address.</summary>
    [Parameter]
    public string Id { get; set; } = string.Empty;

    private string? UnpaidSummary
    {
        get
        {
            if (_lists is not { Unpaid.Count: > 0 } lists)
            {
                return null;
            }

            var summary = FineDisplay.Count(lists.Unpaid.Count) + ", " + FineDisplay.Money(lists.UnpaidTotal) + ".";

            return lists.Unpaid.All(IsFromHere)
                ? summary
                : summary + " Includes fines from other tournaments owed by bowlers registered here.";
        }
    }

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "The cascading authentication state is the Blazor way to read the user.")]
    protected override async Task OnInitializedAsync()
    {
        var user = (await AuthenticationState).User;
        _mayGive = user.HasAnyPermission([Permissions.GiveFines]);
        _mayEdit = user.HasAnyPermission([Permissions.EditFines]);
        _mayDelete = user.HasAnyPermission([Permissions.DeleteFines]);
        _mayWaive = user.HasAnyPermission([Permissions.WaiveFines]);
        _mayRecordPayment = user.HasAnyPermission([Permissions.RecordFinePayments]);

        await LoadAsync();
    }

    private bool IsFromHere(BowlerFineResponse fine) => fine.GivenTournamentId == _tournamentId;

    private bool IsPaidHere(BowlerFineResponse fine) => fine.Status == FineStatusValues.Paid && fine.PaidTournamentId == _tournamentId;

    private static string About(BowlerFineResponse fine) => fine.BowlerName + ", " + fine.Name;

    private static string DeleteMessage(BowlerFineResponse fine)
        => "Delete the " + FineDisplay.Money(fine.Amount) + " fine for " + fine.BowlerName + " (" + fine.Name
            + ")? Do this only for a fine entered by mistake. To let a bowler off, waive it.";

    private static string UndoMessage(BowlerFineResponse fine)
        => "The " + FineDisplay.Money(fine.Amount) + " fine for " + fine.BowlerName + " (" + fine.Name
            + ") goes back to unpaid, and comes off this tournament's income.";

    // No call needs another's answer, so all four run at once. The rows stay on the page while a later load runs.
    private async Task LoadAsync()
    {
        var token = RestartWork();
        _hasFailed = false;
        ShowChanges();

        var tournamentTask = TournamentLoader.LoadAsync(Id, token);
        var squadsTask = Executor.ExecuteAsync("Tournaments", "ListSquads", ct => TournamentsApi.ListSquadsAsync(Id, ct), token);
        var hereTask = Executor.ExecuteAsync(ApiName, "ListTournamentFines", ct => FinesApi.ListTournamentFinesAsync(Id, ct), token);
        var outstandingTask = Executor.ExecuteAsync(ApiName, "ListOutstandingFines", ct => FinesApi.ListOutstandingFinesAsync(Id, ct), token);
        await Task.WhenAll(tournamentTask, squadsTask, hereTask, outstandingTask);

        var tournament = await tournamentTask;
        var squads = await squadsTask;
        var here = await hereTask;
        var outstanding = await outstandingTask;

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (tournament.IsError || squads.IsError || here.IsError || outstanding.IsError)
        {
            // Old rows could show a fine as unpaid that was just paid.
            _lists = null;
            _rules = null;
            _hasFailed = true;
            ShowChanges();
            return;
        }

        var today = DateOnly.FromDateTime(EasternTime.From(TimeProvider.GetUtcNow()).DateTime);

        _tournamentId = tournament.Value.Id;
        _rules = TournamentFineRules.For(tournament.Value.Status, tournament.Value.StartDate, today);
        _finalsDate = today < tournament.Value.EndDate ? today : tournament.Value.EndDate;
        _squads = PortalSquad.ListFrom(squads.Value.Items);
        _lists = TournamentFineLists.From(here.Value.Items, outstanding.Value.Items);
        ShowChanges();
    }

    private void Open(DialogKind kind, BowlerFineResponse? fine = null) => _dialog = new(kind, fine);

    private void CloseDialog() => _dialog = null;

    private Task ReloadAsync()
    {
        CloseDialog();
        return LoadAsync();
    }

    private async Task<ErrorOr<Success>> GiveAsync(FineFormEntry entry)
    {
        var request = new GiveFineRequest { TournamentId = Id, BowlerId = entry.BowlerId, Fine = entry.Fine };
        var given = await Executor.ExecuteAsync(ApiName, "GiveFine", ct => FinesApi.GiveFineAsync(Id, request, ct), CancellationToken.None);

        return given.IsError
            ? given.Errors
            : await FinishAsync(given.Value.Id, "Fine Given", "Fine given to " + entry.BowlerName + ".");
    }

    private async Task<ErrorOr<Success>> ChangeAsync(BowlerFineResponse fine, FineFormEntry entry)
    {
        var request = new EditFineRequest { FineId = fine.Id, Version = fine.Version, Fine = entry.Fine };
        var changed = await Executor.ExecuteAsync(ApiName, "EditFine", ct => FinesApi.EditFineAsync(fine.Id, request, ct), CancellationToken.None);

        return changed.IsError ? changed : await FinishAsync(fine.Id, "Fine Changed", "Changes saved.");
    }

    private async Task<ErrorOr<Success>> MarkPaidAsync(BowlerFineResponse fine, FinePaymentEntry entry)
    {
        var request = new RecordFinePaymentRequest
        {
            FineId = fine.Id,
            Version = fine.Version,
            PaidOn = entry.PaidOn,
            TournamentId = Id,
            SquadId = entry.SquadId,
        };
        var paid = await Executor.ExecuteAsync(ApiName, "RecordFinePayment", ct => FinesApi.RecordFinePaymentAsync(fine.Id, request, ct), CancellationToken.None);

        return paid.IsError ? paid : await FinishAsync(fine.Id, "Fine Paid", "Fine for " + fine.BowlerName + " marked paid.");
    }

    private async Task<ErrorOr<Success>> WaiveAsync(BowlerFineResponse fine, string reason)
    {
        var request = new WaiveFineRequest { FineId = fine.Id, Version = fine.Version, Reason = reason };
        var waived = await Executor.ExecuteAsync(ApiName, "WaiveFine", ct => FinesApi.WaiveFineAsync(fine.Id, request, ct), CancellationToken.None);

        return waived.IsError ? waived : await FinishAsync(fine.Id, "Fine Waived", "Fine for " + fine.BowlerName + " waived.");
    }

    private async Task<ErrorOr<Success>> DeleteAsync(BowlerFineResponse fine)
    {
        var deleted = await Executor.ExecuteAsync(ApiName, "DeleteFine", ct => FinesApi.DeleteFineAsync(fine.Id, fine.Version, ct), CancellationToken.None);

        return deleted.IsError ? deleted : await FinishAsync(null, "Fine Deleted", "Fine for " + fine.BowlerName + " deleted.");
    }

    private async Task<ErrorOr<Success>> UndoAsync(BowlerFineResponse fine)
    {
        var undone = await Executor.ExecuteAsync(ApiName, "UndoFinePayment", ct => FinesApi.UndoFinePaymentAsync(fine.Id, fine.Version, ct), CancellationToken.None);

        return undone.IsError ? undone : await FinishAsync(fine.Id, "Payment Undone", "Fine for " + fine.BowlerName + " is unpaid again.");
    }

    private async Task<ErrorOr<Success>> FinishAsync(string? changedId, string title, string message)
    {
        _dialog = null;
        _changedId = changedId;
        Toasts.Show(title, message, NotifySeverity.Success);

        if (!_isDisposed)
        {
            await LoadAsync();
        }

        return Result.Success;
    }

    private void ShowChanges()
    {
        if (!_isDisposed)
        {
            StateHasChanged();
        }
    }

    private CancellationToken RestartWork()
    {
        StopWork();
        _work = new CancellationTokenSource();
        return _work.Token;
    }

    private void StopWork()
    {
        _work?.Cancel();
        _work?.Dispose();
        _work = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        StopWork();
    }
}
```

`Fines/FineFormEntry.cs` and `Fines/FineBowler.cs`

```csharp
using Neba.Api.Contracts.Fines;

namespace Neba.Website.Server.Tournaments.Portal.Fines;

/// <summary>What staff entered in <see cref="FineFormModal"/>.</summary>
public sealed record FineFormEntry(string BowlerId, string BowlerName, BowlerFineInput Fine);

/// <summary>The bowler chosen for a new fine.</summary>
public sealed record FineBowler(string Id, string Name);
```

`Fines/FineBowlerField.razor`

```razor
@using Neba.Api.Contracts.Fines
@using Neba.Api.Contracts.Fines.ListRegisteredBowlers
@using Neba.Website.Server.Fines
@using Neba.Website.Server.Management.TaxReporting

@* Each choice removes the control that had focus, so focus moves here and Tab goes to the next control. *@
<div class="fine-bowler" role="group" aria-label="Bowler" tabindex="-1" @ref="_root">
    @if (Value is not null)
    {
        <p class="fine-bowler-label">Bowler</p>
        <div class="fine-bowler-picked">
            @Value.Name
            <FineButton Text="Choose another" About="bowler" OnClick="@(() => ChangeAsync(null))" />
        </div>
    }
    else
    {
        <FineField InputId="fine-bowler" Label="Bowler" Required="true" Problem="@Problem">
            @if (_searchesAll)
            {
                <BowlerPicker Id="fine-bowler" EmptyLabel="Find any bowler by name"
                              OnPicked="@(bowler => ChangeAsync(new FineBowler(bowler.BowlerId, bowler.Name)))" />
            }
            else
            {
                <NebaAutocomplete Id="fine-bowler" TValue="string" TItem="RegisteredBowlerResponse" Items="@Registered"
                                  ValueChanged="PickRegisteredAsync"
                                  DisplayText="@(bowler => bowler.UsbcId is null ? bowler.BowlerName : bowler.BowlerName + " (" + bowler.UsbcId + ")")"
                                  ItemValue="@(bowler => bowler.BowlerId)"
                                  Placeholder="Search bowlers registered here" EmptyLabel="Choose a bowler registered here"
                                  NoResultsText="No bowler registered here has that name." />
            }
            <button type="button" class="fine-bowler-switch" @onclick="@(() => _searchesAll = !_searchesAll)">
                @(_searchesAll ? "Show only bowlers registered here" : "Not registered here? Search all bowlers")
            </button>
        </FineField>
    }
</div>

@code {
    private ElementReference _root;
    private bool _searchesAll;
    private bool _movesFocus;

    [Parameter, EditorRequired]
    public IReadOnlyCollection<RegisteredBowlerResponse> Registered { get; set; } = [];

    [Parameter, EditorRequired]
    public FineBowler? Value { get; set; }

    [Parameter, EditorRequired]
    public EventCallback<FineBowler?> ValueChanged { get; set; }

    [Parameter]
    public string? Problem { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_movesFocus)
        {
            _movesFocus = false;
            await _root.FocusAsync(preventScroll: true);
        }
    }

    private Task PickRegisteredAsync(string? bowlerId)
        => Registered.FirstOrDefault(bowler => bowler.BowlerId == bowlerId) is { } picked
            ? ChangeAsync(new FineBowler(picked.BowlerId, picked.BowlerName))
            : Task.CompletedTask;

    private Task ChangeAsync(FineBowler? bowler)
    {
        _movesFocus = true;
        return ValueChanged.InvokeAsync(bowler);
    }
}
```

```css
.fine-bowler:focus { outline: none; }
.fine-bowler-label { margin: 0 0 0.25rem; font-size: 0.875rem; font-weight: 500; }
.fine-bowler-picked { display: flex; align-items: center; justify-content: space-between; margin-bottom: 1rem; padding: 0.375rem 0.375rem 0.375rem 0.75rem; border: 1px solid var(--neba-border); border-radius: var(--neba-radius); }
.fine-bowler-switch { margin-top: 0.25rem; padding: 0.25rem 0; border: 0; background: none; color: var(--neba-blue-700); font-size: 0.875rem; font-weight: 500; cursor: pointer; }
```

`Fines/FineFormModal.razor`

```razor
@using ErrorOr
@using Neba.Api.Contracts.Fines
@using Neba.Api.Contracts.Fines.ListFineTemplates
@using Neba.Api.Contracts.Fines.ListRegisteredBowlers
@using Neba.Website.Server.Fines
@using Neba.Website.Server.Services
@implements IDisposable
@inject ApiExecutor Executor
@inject IFinesApi FinesApi

@* A new fine starts at the bowler field, which opens its list on focus and would cover the switch below it. Focus stays
   on the dialog, so Tab goes to the field. *@
<FineDialog Title="@(Fine is null ? "Give a fine" : "Change fine")" SaveLabel="@(Fine is null ? "Give fine" : "Save changes")"
            IsDirty="@_isDirty" IsReady="@(_templates is not null)" FocusFirstField="@(Fine is not null)"
            OnSaveAsync="SaveAsync" OnClose="OnClose" OnReload="OnReload">
    @if (_hasFailed)
    {
        <div role="alert">
            <p>The list of fines could not be loaded.</p>
            <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadAsync">Try again</button>
        </div>
    }
    else if (_templates is null)
    {
        @* The dialog waits for aria-busy to go before it moves focus to the first field. *@
        <div aria-busy="true"><NebaSkeletonLoader Type="SkeletonType.Text" Rows="6" /></div>
    }
    else
    {
        if (Fine is null)
        {
            <FineBowlerField Registered="@_registered" Value="@_bowler" ValueChanged="ChooseBowler" Problem="@_bowlerProblem" />
        }
        else
        {
            <div class="fine-form-bowler">
                <p class="fine-form-label">Bowler</p>
                <strong>@Fine.BowlerName</strong>
                <p class="fine-form-hint">Wrong bowler? Delete this fine and give it again.</p>
            </div>
        }

        <FineField InputId="fine-template" Label="Fine" Required="true" Problem="@_templateProblem">
            <select id="fine-template" class="neba-select" aria-invalid="@(_templateProblem is null ? null : "true")"
                    aria-describedby="@FineField.DescribedBy("fine-template", null, _templateProblem)"
                    @bind:get="_templateId" @bind:set="ChooseTemplate">
                <option value="">Choose a fine</option>
                @foreach (var template in Choices)
                {
                    <option @key="template.Id" value="@template.Id">@NameOf(template)</option>
                }
            </select>
        </FineField>

        <div class="fine-form-pair">
            <FineAmountField Id="fine-amount" Text="@_amountText" TextChanged="ChangeAmount" Problem="@_amountProblem" />
            <FineField InputId="fine-squad" Label="Squad">
                <select id="fine-squad" class="neba-select" @bind="_squadId" @bind:after="MarkDirty">
                    <option value="">No squad</option>
                    @foreach (var squad in Squads)
                    {
                        <option @key="squad.Id" value="@squad.Id">@squad.Name, @squad.When</option>
                    }
                </select>
            </FineField>
        </div>

        <FineField InputId="fine-note" Label="Note" Hint="@NoteHint">
            <textarea id="fine-note" class="neba-textarea" rows="2" maxlength="@FineLimits.MaxNoteLength"
                      aria-describedby="@FineField.DescribedBy("fine-note", NoteHint, null)"
                      @bind="_note" @bind:event="oninput" @bind:after="MarkDirty"></textarea>
        </FineField>
    }
</FineDialog>

@code {
    private const string NoteHint = "Staff who can see fines can read it.";

    private readonly CancellationTokenSource _leaving = new();

    private IReadOnlyCollection<FineTemplateResponse>? _templates;
    private IReadOnlyCollection<RegisteredBowlerResponse> _registered = [];
    private bool _hasFailed;

    private FineBowler? _bowler;
    private string _templateId = string.Empty;
    private string _amountText = string.Empty;
    private string _squadId = string.Empty;
    private string? _note;

    private string? _bowlerProblem;
    private string? _templateProblem;
    private string? _amountProblem;
    private bool _isDirty;

    /// <summary>The fine to change, or null to give a new one.</summary>
    [Parameter]
    public BowlerFineResponse? Fine { get; set; }

    /// <summary>The tournament a new fine is given at. Its registered bowlers are the choices.</summary>
    [Parameter]
    public string? TournamentId { get; set; }

    [Parameter, EditorRequired]
    public IReadOnlyList<PortalSquad> Squads { get; set; } = [];

    [Parameter, EditorRequired]
    public Func<FineFormEntry, Task<ErrorOr<Success>>> OnSaveAsync { get; set; } = default!;

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnReload { get; set; }

    // A retired fine can't be given, but one given before it was retired keeps it.
    private IEnumerable<FineTemplateResponse> Choices
        => (_templates ?? [])
            .Where(template => !template.IsRetired || template.Id == Fine?.FineTemplateId)
            .OrderBy(NameOf, StringComparer.OrdinalIgnoreCase);

    // A fine keeps the name it was given under, even after the list's entry is renamed.
    private string NameOf(FineTemplateResponse template)
        => Fine is not null && template.Id == Fine.FineTemplateId ? Fine.Name : template.Name;

    protected override Task OnInitializedAsync()
    {
        if (Fine is not null)
        {
            _bowler = new(Fine.BowlerId, Fine.BowlerName);
            _templateId = Fine.FineTemplateId;
            _amountText = FineDisplay.AmountText(Fine.Amount);
            _squadId = Fine.GivenSquadId ?? string.Empty;
            _note = Fine.Note;
        }

        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _hasFailed = false;

        var templatesTask = Executor.ExecuteAsync("Fines", "ListFineTemplates", FinesApi.ListFineTemplatesAsync, _leaving.Token);

        if (Fine is null && TournamentId is not null)
        {
            var registered = await Executor.ExecuteAsync(
                "Fines", "ListRegisteredBowlers", ct => FinesApi.ListRegisteredBowlersAsync(TournamentId, ct), _leaving.Token);

            // Search all bowlers still works without this list, but an empty one would say that nobody is registered.
            _hasFailed = registered.IsError;
            _registered = registered.IsError ? [] : registered.Value.Items;
        }

        var templates = await templatesTask;
        _hasFailed = _hasFailed || templates.IsError;
        _templates = _hasFailed ? null : templates.Value.Items;
    }

    private void MarkDirty() => _isDirty = true;

    private void ChooseBowler(FineBowler? bowler)
    {
        _bowler = bowler;
        _bowlerProblem = null;
        MarkDirty();
    }

    private void ChooseTemplate(string? templateId)
    {
        _templateId = templateId ?? string.Empty;
        _templateProblem = null;
        MarkDirty();

        if (_templates?.FirstOrDefault(template => template.Id == _templateId) is { } chosen)
        {
            // Going back to the fine it already was brings its own amount back, not the list's.
            _amountText = FineDisplay.AmountText(chosen.Id == Fine?.FineTemplateId ? Fine.Amount : chosen.DefaultAmount);
            _amountProblem = null;
        }
    }

    private void ChangeAmount(string text)
    {
        _amountText = text;
        MarkDirty();
    }

    private async Task<ErrorOr<Success>?> SaveAsync()
    {
        _bowlerProblem = _bowler is null ? "Choose a bowler." : null;
        _templateProblem = _templateId.Length == 0 ? "Choose a fine." : null;
        var hasAmount = FineDisplay.TryParseAmount(_amountText, out var amount, out _amountProblem);
        StateHasChanged();

        if (_bowler is null || _templateProblem is not null || !hasAmount)
        {
            return null;
        }

        return await OnSaveAsync(new(_bowler.Id, _bowler.Name, new BowlerFineInput
        {
            FineTemplateId = _templateId,
            Amount = amount,
            SquadId = _squadId.Length == 0 ? null : _squadId,
            Note = string.IsNullOrWhiteSpace(_note) ? null : _note.Trim(),
        }));
    }

    public void Dispose()
    {
        _leaving.Cancel();
        _leaving.Dispose();
    }
}
```

```css
.fine-form-pair { display: grid; grid-template-columns: 7.5rem minmax(0, 1fr); gap: 0 0.75rem; }
/* The longest squad, "Squad 2, Wednesday, 10:00 AM", needs the room. */
.fine-form-pair select { padding-inline: 0.5rem 0; font-size: 0.9375rem; }
.fine-form-bowler { margin-bottom: 1rem; }
.fine-form-label { margin: 0 0 0.25rem; font-size: 0.875rem; font-weight: 500; }
.fine-form-hint { margin: 0.25rem 0 0; color: var(--neba-gray-600); font-size: 0.8125rem; }
@media (max-width: 767px) { .fine-form-pair { grid-template-columns: minmax(0, 1fr); } }
```

`Fines/WaiveFineModal.razor`

```razor
@using ErrorOr
@using Neba.Api.Contracts.Fines
@using Neba.Website.Server.Fines

<FineDialog Title="Waive fine" SaveLabel="Waive fine" IsDirty="@_isDirty" OnSaveAsync="SaveAsync" OnClose="OnClose" OnReload="OnReload">
    <FineSummary Fine="@Fine" />
    <FineField InputId="fine-waive-reason" Label="Reason" Required="true" Hint="@Hint" Problem="@_problem">
        <textarea id="fine-waive-reason" class="neba-textarea" rows="3" maxlength="@FineLimits.MaxNoteLength"
                  aria-invalid="@(_problem is null ? null : "true")"
                  aria-describedby="@FineField.DescribedBy("fine-waive-reason", Hint, _problem)"
                  @bind="_reason" @bind:event="oninput" @bind:after="@(() => _isDirty = true)"></textarea>
    </FineField>
</FineDialog>

@code {
    private const string Hint = "A waive can't be undone.";

    private string? _reason;
    private string? _problem;
    private bool _isDirty;

    [Parameter, EditorRequired]
    public BowlerFineResponse Fine { get; set; } = default!;

    [Parameter, EditorRequired]
    public Func<string, Task<ErrorOr<Success>>> OnSaveAsync { get; set; } = default!;

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnReload { get; set; }

    private async Task<ErrorOr<Success>?> SaveAsync()
    {
        _problem = string.IsNullOrWhiteSpace(_reason) ? "Enter a reason." : null;
        StateHasChanged();

        if (_problem is not null)
        {
            return null;
        }

        return await OnSaveAsync(_reason!.Trim());
    }
}
```

### Management Portal (`Management/Bowlers/Fines/`)

`FinesModule.cs`

```csharp
using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Management.Bowlers.Fines;

internal static class FinesModule
{
    public const string Route = "/management/fines";

    public const string ListRoute = Route + "/list";

    /// <summary>The value of <c>Permissions.ViewFines.PolicyName</c>, which an attribute cannot read.</summary>
    public const string Policy = "Permission:Fines.View";

    /// <summary>Every unpaid fine. Home and a complete tournament's fines page link here.</summary>
    public const string UnpaidHref = Route + "?status=" + FineStatusValues.Unpaid;

    public static readonly ManagementModule Module = new()
    {
        Name = "Fines",
        Group = ManagementGroups.Bowlers,
        Route = Route,
        Icon = "receipt_long",
        Permission = Permissions.ViewFines,
    };
}
```

`FinesWaitingWork.cs`

```csharp
using ErrorOr;

using Neba.Api.Contracts.Fines;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.Bowlers.Fines;

internal sealed class FinesWaitingWork(ApiExecutor executor, IFinesApi finesApi) : IWaitingWorkSource
{
    public ManagementModule Owner => FinesModule.Module;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        var result = await executor.ExecuteAsync("Fines", "GetFineCounts", finesApi.GetFineCountsAsync, cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        IReadOnlyCollection<WaitingWork> lines = [new(result.Value.Unpaid, "unpaid fine", "unpaid fines", FinesModule.UnpaidHref)];

        return lines.ToErrorOr();
    }
}
```

`FineListQuery.cs`

```csharp
using System.Globalization;

using Neba.Api.Contracts.Fines;

namespace Neba.Website.Server.Management.Bowlers.Fines;

/// <summary>The list's state, as its address holds it.</summary>
internal sealed record FineListQuery
{
    /// <summary>The first year with fines on the website.</summary>
    private const int FirstYear = 2026;

    public required int CurrentYear { get; init; }

    public required int Year { get; init; }

    /// <summary>One of <see cref="FineStatusValues"/>, or null for all.</summary>
    public string? Status { get; init; }

    public int Page { get; init; } = 1;

    /// <summary>Unpaid fines show from every year, so the year does nothing.</summary>
    public bool IsEveryYear => Status == FineStatusValues.Unpaid;

    /// <summary>The years to choose from, newest first.</summary>
    public IEnumerable<int> Years => Enumerable.Range(FirstYear, Math.Max(CurrentYear - FirstYear + 1, 1)).Reverse();

    public static FineListQuery Parse(string? year, string? status, string? page, int currentYear)
    {
        var asked = Number(year);

        return new()
        {
            CurrentYear = currentYear,
            Year = asked >= FirstYear && asked <= currentYear ? asked.Value : currentYear,
            Status = status is FineStatusValues.Unpaid or FineStatusValues.Paid or FineStatusValues.Waived ? status : null,
            Page = Number(page) is { } number && number > 1 ? number : 1,
        };
    }

    /// <summary>The address. Leaves out the current year, All and page 1.</summary>
    public string ToHref()
    {
        List<string> query = [];

        if (Status is not null)
        {
            query.Add("status=" + Status);
        }

        if (Year != CurrentYear)
        {
            query.Add("year=" + Year.ToString(CultureInfo.InvariantCulture));
        }

        if (Page > 1)
        {
            query.Add("page=" + Page.ToString(CultureInfo.InvariantCulture));
        }

        return query.Count == 0 ? FinesModule.Route : FinesModule.Route + "?" + string.Join('&', query);
    }

    private static int? Number(string? text)
        => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : null;
}
```

`FinesPage.razor`

```razor
@page "/management/fines"
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.Fines
@using Neba.Website.Server.Fines
@using Neba.Website.Server.Tournaments.Portal
@attribute [Authorize(Policy = FinesModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))

<PageTitle>Fines - BowlNEBA</PageTitle>

<ManagementPageHeader Title="Fines" Description="Fines given or paid in the year, and every unpaid one" HelpDocName="manage-fines">
    <Actions><a class="neba-btn neba-btn-secondary" href="@FinesModule.ListRoute">List of fines</a></Actions>
</ManagementPageHeader>

@if (_query is { } query)
{
    <div class="fines-tools">
        <nav class="fines-tabs" aria-label="Status">
            @foreach (var status in Statuses)
            {
                <a @key="@(status ?? "All")" href="@((query with { Status = status, Page = 1 }).ToHref())"
                   aria-current="@(status == query.Status ? "page" : null)">@(status ?? "All")</a>
            }
        </nav>
        @if (query.IsEveryYear)
        {
            <span class="mgmt-muted">From every year</span>
        }
        else
        {
            <label class="fines-year">
                Year
                <select class="neba-select" value="@query.Year" @onchange="ChooseYear">
                    @foreach (var year in query.Years)
                    {
                        <option @key="year" value="@year">@year</option>
                    }
                </select>
            </label>
        }
        @if (_list is not null)
        {
            <span class="fines-range mgmt-muted mgmt-small">@ManagementPager.RangeText(_list.PageNumber, _list.PageSize, _list.TotalItems)</span>
        }
    </div>
}

@if (_hasFailed)
{
    <div class="mgmt-sheet mgmt-state" role="alert">
        <p>The fines could not be loaded.</p>
        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="ReloadAsync">Try again</button>
    </div>
}
else
{
    <DelayedSkeleton IsLoading="@(_list is null)" Label="Loading fines">
        <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="8" /></div></Skeleton>
        <ChildContent>
            @if (_list is { TotalItems: 0 })
            {
                <div class="mgmt-sheet mgmt-state"><p>No fines to show.</p></div>
            }
            else if (_list is not null)
            {
                <div class="mgmt-sheet fines-scroll">
                    <table class="neba-table neba-data-table fines-table">
                        <thead>
                            <tr>
                                <th scope="col">Bowler</th>
                                <th scope="col">Fine</th>
                                <th scope="col" class="fines-amount">Amount</th>
                                <th scope="col">Status</th>
                                <th scope="col">Given at</th>
                                <th scope="col">Paid or waived</th>
                                <th scope="col"><span class="sr-only">Actions</span></th>
                            </tr>
                        </thead>
                        <tbody>
                            @foreach (var fine in _list.Items)
                            {
                                @* Each cell after the third holds one element, which the phone layout puts beside its label. *@
                                <tr @key="fine.Id" class="@(fine.Id == _changedId ? "fines-changed" : null)">
                                    <td>@fine.BowlerName</td>
                                    <td>@fine.Name</td>
                                    <td class="fines-amount">@FineDisplay.Money(fine.Amount)</td>
                                    <td><span><span class="mgmt-pill @PillClass(fine.Status)">@fine.Status</span></span></td>
                                    <td>
                                        <span>
                                            <a class="neba-link" href="@TournamentAreas.Fines.Href(fine.GivenTournamentId)">@fine.GivenTournamentName</a>
                                            <span class="fines-when">@FineDisplay.Date(fine.GivenTournamentStartDate)</span>
                                        </span>
                                    </td>
                                    <td class="@(fine.Status == FineStatusValues.Unpaid ? "fines-blank" : null)">
                                        <span>
                                            @if (fine.PaidOn is { } paidOn)
                                            {
                                                @FineDisplay.Date(paidOn)
                                                <span class="fines-when">@(fine.PaidTournamentName is null ? "Between tournaments" : "At " + fine.PaidTournamentName)</span>
                                            }
                                            else
                                            {
                                                @fine.WaiveReason
                                            }
                                        </span>
                                    </td>
                                    <td class="@(MayMarkPaid(fine) || MayUndo(fine) ? null : "fines-blank")">
                                        @if (MayMarkPaid(fine))
                                        {
                                            <FineButton Text="Mark paid" About="@About(fine)" Look="FineButtonLook.Primary"
                                                        OnClick="@(() => Open(fine, undoes: false))" />
                                        }
                                        else if (MayUndo(fine))
                                        {
                                            <FineButton Text="Undo payment" About="@About(fine)" OnClick="@(() => Open(fine, undoes: true))" />
                                        }
                                    </td>
                                </tr>
                            }
                        </tbody>
                    </table>
                </div>
                @if (_list.TotalItems > PageSize)
                {
                    <div class="fines-pager">
                        <ManagementPager PageNumber="@_list.PageNumber" PageSize="@_list.PageSize" TotalItems="@_list.TotalItems"
                                         PageHref="@PageHref" ShowPageNumber="true" AriaLabel="Fines pages" />
                    </div>
                }
            }
        </ChildContent>
    </DelayedSkeleton>
}

@if (_dialog is { } dialog)
{
    if (dialog.Undoes)
    {
        <ConfirmFineModal Title="Undo this payment?" Message="@UndoMessage(dialog.Fine)" ConfirmLabel="Undo payment"
                          ConfirmButtonClass="neba-btn-primary"
                          OnConfirmAsync="@(() => UndoAsync(dialog.Fine))" OnClose="CloseDialog" OnReload="ReloadAsync" />
    }
    else
    {
        <MarkFinePaidModal Fine="@dialog.Fine" ShowTournament="true" StartingDate="@Today"
                           OnSaveAsync="@(entry => MarkPaidAsync(dialog.Fine, entry))" OnClose="CloseDialog" OnReload="ReloadAsync" />
    }
}
```

`FinesPage.razor.css`

```css
.fines-tools { display: flex; flex-wrap: wrap; gap: 0.625rem 1rem; align-items: center; margin-bottom: 0.875rem; }
.fines-tabs { display: flex; overflow: hidden; border: 1px solid var(--neba-border); border-radius: var(--neba-radius); background: #fff; }
.fines-tabs a { padding: 0.4375rem 0.875rem; color: inherit; font-size: 0.875rem; font-weight: 500; text-decoration: none; }
.fines-tabs a + a { border-left: 1px solid var(--neba-border); }
.fines-tabs a:hover { background: #eef0fb; }
.fines-tabs a[aria-current] { background: var(--neba-blue-700); color: #fff; }
.fines-tabs a:focus-visible { outline: 2px solid var(--neba-blue-700); outline-offset: -3px; }
.fines-tabs a[aria-current]:focus-visible { outline-color: #fff; }
.fines-year { display: inline-flex; gap: 0.5rem; align-items: center; font-size: 0.875rem; font-weight: 500; }
.fines-year .neba-select { width: auto; }
.fines-range { margin-left: auto; }
.fines-scroll { overflow-x: auto; }
.fines-table { font-size: 0.875rem; --neba-data-table-first-col: minmax(0, 1.6fr); --neba-data-table-detail-left: 1 / 3; --neba-data-table-detail-inset: 1rem; }
.fines-table tbody td { vertical-align: top; }
.fines-table tbody td:first-child { font-weight: 600; }
.fines-table .fines-amount { text-align: right; font-weight: 600; font-variant-numeric: tabular-nums; }
.fines-when { display: block; color: var(--neba-gray-600); white-space: nowrap; }
.fines-pager { margin-top: 0.75rem; }
.fines-changed { animation: fines-changed 1.6s ease-out; }
@keyframes fines-changed { from { background: #f7e7c2; } to { background: transparent; } }
@media (max-width: 767px) {
    .fines-tabs { width: 100%; }
    .fines-tabs a { flex: 1; padding-inline: 0.25rem; text-align: center; }
    .fines-range { margin-left: 0; }
    /* An open row would show the label with nothing under it. */
    .fines-table td.fines-blank { display: none !important; }
}
@media (prefers-reduced-motion: reduce) { .fines-changed { animation: none; } }
```

`FinesPage.razor.cs`

```csharp
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

using ErrorOr;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.Fines.RecordFinePayment;
using Neba.Api.Contracts.Security;
using Neba.Website.Server.Fines;
using Neba.Website.Server.Notifications;
using Neba.Website.Server.Services;
using Neba.Website.Server.Time;

namespace Neba.Website.Server.Management.Bowlers.Fines;

/// <summary>The fines given or paid in one year, and every unpaid one.</summary>
public sealed partial class FinesPage : ComponentBase, IDisposable
{
    private const string ApiName = "Fines";
    private const int PageSize = 25;

    private static readonly IReadOnlyList<string?> Statuses =
        [null, FineStatusValues.Unpaid, FineStatusValues.Paid, FineStatusValues.Waived];

    private sealed record OpenDialog(BowlerFineResponse Fine, bool Undoes);

    private CancellationTokenSource? _work;
    private bool _isDisposed;

    private FineListQuery? _query;
    private PaginationResponse<BowlerFineResponse>? _list;
    private bool _hasFailed;
    private OpenDialog? _dialog;
    private string? _changedId;
    private bool _mayRecordPayment;

    [Inject] private ApiExecutor Executor { get; set; } = default!;
    [Inject] private IFinesApi FinesApi { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private ToastService Toasts { get; set; } = default!;
    [Inject] private TimeProvider TimeProvider { get; set; } = default!;

    [CascadingParameter] private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    /// <summary>The year in the address; none means the current one.</summary>
    [SupplyParameterFromQuery(Name = "year")]
    public string? Year { get; set; }

    /// <summary>The status in the address; none means all.</summary>
    [SupplyParameterFromQuery(Name = "status")]
    public string? Status { get; set; }

    /// <summary>The page in the address; none means the first.</summary>
    [SupplyParameterFromQuery(Name = "page")]
    public string? Page { get; set; }

    private DateOnly Today => DateOnly.FromDateTime(EasternTime.From(TimeProvider.GetUtcNow()).DateTime);

    /// <inheritdoc />
    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "The cascading authentication state is the Blazor way to read the user.")]
    protected override async Task OnInitializedAsync()
        => _mayRecordPayment = (await AuthenticationState).User.HasAnyPermission([Permissions.RecordFinePayments]);

    /// <inheritdoc />
    protected override Task OnParametersSetAsync()
    {
        // On the way to another portal page, this one still hears the new address.
        if (!IsAtThisPage())
        {
            return Task.CompletedTask;
        }

        var query = FineListQuery.Parse(Year, Status, Page, Today.Year);

        return query == _query ? Task.CompletedTask : LoadAsync(query);
    }

    private bool IsAtThisPage()
        => string.Equals(Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath, FinesModule.Route, StringComparison.OrdinalIgnoreCase);

    private bool MayMarkPaid(BowlerFineResponse fine) => _mayRecordPayment && fine.Status == FineStatusValues.Unpaid;

    // A payment at a tournament is undone on that tournament's page.
    private bool MayUndo(BowlerFineResponse fine)
        => _mayRecordPayment && fine.Status == FineStatusValues.Paid && fine.PaidTournamentId is null;

    private static string About(BowlerFineResponse fine) => fine.BowlerName + ", " + fine.Name;

    private static string? PillClass(string status)
        => status switch
        {
            FineStatusValues.Unpaid => "mgmt-pill-warn",
            FineStatusValues.Paid => "mgmt-pill-good",
            _ => null,
        };

    private static string UndoMessage(BowlerFineResponse fine)
        => "The " + FineDisplay.Money(fine.Amount) + " fine for " + fine.BowlerName + " (" + fine.Name + ") goes back to unpaid.";

    private string PageHref(int page) => (_query! with { Page = page }).ToHref();

    private void ChooseYear(ChangeEventArgs change)
    {
        if (int.TryParse(change.Value as string, NumberStyles.None, CultureInfo.InvariantCulture, out var year))
        {
            Navigation.NavigateTo((_query! with { Year = year, Page = 1 }).ToHref());
        }
    }

    private async Task LoadAsync(FineListQuery query)
    {
        var token = RestartWork();

        // The rows stay while the person pages through one list, or after a save.
        if (_query is null || query with { Page = 1 } != _query with { Page = 1 })
        {
            _list = null;
        }

        _query = query;
        _hasFailed = false;
        ShowChanges();

        var result = await Executor.ExecuteAsync(
            ApiName, "ListFines", ct => FinesApi.ListFinesAsync(query.Year, query.Status, query.Page, PageSize, ct), token);

        if (token.IsCancellationRequested)
        {
            return;
        }

        if (result.IsError)
        {
            _list = null;
            _hasFailed = true;
            ShowChanges();
            return;
        }

        var lastPage = Math.Max(result.Value.TotalPages, 1);

        if (query.Page > lastPage)
        {
            // Marking the last fine on a page paid can empty it. Never navigate after the person has left.
            if (IsAtThisPage())
            {
                _list = null;
                Navigation.NavigateTo((query with { Page = lastPage }).ToHref(), replace: true);
            }

            return;
        }

        _list = result.Value;
        ShowChanges();
    }

    private void Open(BowlerFineResponse fine, bool undoes) => _dialog = new(fine, undoes);

    private void CloseDialog() => _dialog = null;

    private Task ReloadAsync()
    {
        CloseDialog();
        return _query is null ? Task.CompletedTask : LoadAsync(_query);
    }

    private async Task<ErrorOr<Success>> MarkPaidAsync(BowlerFineResponse fine, FinePaymentEntry entry)
    {
        var request = new RecordFinePaymentRequest { FineId = fine.Id, Version = fine.Version, PaidOn = entry.PaidOn };
        var paid = await Executor.ExecuteAsync(ApiName, "RecordFinePayment", ct => FinesApi.RecordFinePaymentAsync(fine.Id, request, ct));

        return paid.IsError ? paid : await FinishAsync(fine.Id, "Fine Paid", "Fine for " + fine.BowlerName + " marked paid.");
    }

    private async Task<ErrorOr<Success>> UndoAsync(BowlerFineResponse fine)
    {
        var undone = await Executor.ExecuteAsync(ApiName, "UndoFinePayment", ct => FinesApi.UndoFinePaymentAsync(fine.Id, fine.Version, ct));

        return undone.IsError ? undone : await FinishAsync(fine.Id, "Payment Undone", "Fine for " + fine.BowlerName + " is unpaid again.");
    }

    private async Task<ErrorOr<Success>> FinishAsync(string changedId, string title, string message)
    {
        _changedId = changedId;
        Toasts.Show(title, message, NotifySeverity.Success);

        if (!_isDisposed)
        {
            await ReloadAsync();
        }

        return Result.Success;
    }

    private void ShowChanges()
    {
        if (!_isDisposed)
        {
            StateHasChanged();
        }
    }

    private CancellationToken RestartWork()
    {
        StopWork();
        _work = new CancellationTokenSource();
        return _work.Token;
    }

    private void StopWork()
    {
        _work?.Cancel();
        _work?.Dispose();
        _work = null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _isDisposed = true;
        StopWork();
    }
}
```

`FineTemplatesPage.razor`

```razor
@page "/management/fines/list"
@using System.Diagnostics.CodeAnalysis
@using ErrorOr
@using Microsoft.AspNetCore.Authorization
@using Neba.Api.Contracts.Fines
@using Neba.Api.Contracts.Fines.CreateFineTemplate
@using Neba.Api.Contracts.Fines.ListFineTemplates
@using Neba.Api.Contracts.Fines.UpdateFineTemplate
@using Neba.Api.Contracts.Security
@using Neba.Website.Server.Fines
@using Neba.Website.Server.Services
@attribute [Authorize(Policy = FinesModule.Policy)]
@rendermode @(new InteractiveServerRenderMode(prerender: false))
@implements IDisposable
@inject ApiExecutor Executor
@inject IFinesApi FinesApi
@inject ToastService Toasts

<PageTitle>List of Fines - BowlNEBA</PageTitle>

<ManagementPageHeader Title="List of Fines" Description="What staff can choose from when they give a fine" HelpDocName="manage-fines">
    <Actions>
        <a class="neba-btn neba-btn-secondary" href="@FinesModule.Route">Back to fines</a>
        <AuthorizeView Policy="@Permissions.CreateFineTemplates.PolicyName">
            <button type="button" class="neba-btn neba-btn-primary" @onclick="@(() => _isAdding = true)">Add a fine</button>
        </AuthorizeView>
    </Actions>
</ManagementPageHeader>

<FineSaveAlert Problem="@_problem" OnReload="ReloadAsync" />

@if (_hasFailed)
{
    <div class="mgmt-sheet mgmt-state" role="alert">
        <p>The list of fines could not be loaded.</p>
        <button type="button" class="neba-btn neba-btn-sm neba-btn-secondary" @onclick="LoadAsync">Try again</button>
    </div>
}
else
{
    <DelayedSkeleton IsLoading="@(_templates is null)" Label="Loading the list of fines">
        <Skeleton><div class="mgmt-sheet mgmt-pad"><NebaSkeletonLoader Type="SkeletonType.Table" Rows="5" /></div></Skeleton>
        <ChildContent>
            @if (_templates is not null)
            {
                <FineSection Title="In use" SummaryId="@DeleteReasonId"
                             Summary="A fine that has been given can't be deleted. Retire it instead.">
                    @if (InUse.Any())
                    {
                        <ul class="mgmt-sheet fines-list">@Rows(InUse)</ul>
                    }
                    else
                    {
                        <p class="mgmt-sheet fines-empty">No fines to choose from.</p>
                    }
                </FineSection>
                @if (Retired.Any())
                {
                    <FineSection Title="Retired" Summary="Can't be given. Fines already given keep them.">
                        <ul class="mgmt-sheet fines-list">@Rows(Retired)</ul>
                    </FineSection>
                }
            }
        </ChildContent>
    </DelayedSkeleton>
}

@if (_isAdding)
{
    <FineTemplateModal TakenNames="@TakenNames(null)" OnSaveAsync="AddAsync" OnClose="CloseDialogs" OnReload="ReloadAsync" />
}
else if (_editing is { } editing)
{
    <FineTemplateModal Template="@editing" TakenNames="@TakenNames(editing)"
                       OnSaveAsync="@(input => EditAsync(editing, input))" OnClose="CloseDialogs" OnReload="ReloadAsync" />
}
else if (_deleting is { } deleting)
{
    <ConfirmFineModal Title="Delete this fine from the list?" ConfirmLabel="Delete"
                      Message="@(deleting.Name + " has never been given, so it can be deleted.")"
                      OnConfirmAsync="@(() => DeleteAsync(deleting))" OnClose="CloseDialogs" OnReload="ReloadAsync" />
}

@code {
    private const string ApiName = "Fines";
    private const string DeleteReasonId = "why-no-delete";

    private readonly CancellationTokenSource _leaving = new();

    private IReadOnlyCollection<FineTemplateResponse>? _templates;
    private bool _hasFailed;
    private FineSaveProblem? _problem;
    private string? _changedId;

    private bool _isAdding;
    private FineTemplateResponse? _editing;
    private FineTemplateResponse? _deleting;
    private bool _isRetiring;

    private bool _mayEdit;
    private bool _mayDelete;

    [CascadingParameter]
    private Task<AuthenticationState> AuthenticationState { get; set; } = default!;

    private IEnumerable<FineTemplateResponse> InUse => ByName(isRetired: false);

    private IEnumerable<FineTemplateResponse> Retired => ByName(isRetired: true);

    private IEnumerable<FineTemplateResponse> ByName(bool isRetired)
        => (_templates ?? [])
            .Where(template => template.IsRetired == isRetired)
            .OrderBy(template => template.Name, StringComparer.OrdinalIgnoreCase);

    // Every other name in the list, retired ones too.
    private IReadOnlyCollection<string> TakenNames(FineTemplateResponse? except)
        => [.. (_templates ?? []).Where(template => template.Id != except?.Id).Select(template => template.Name)];

    private RenderFragment Rows(IEnumerable<FineTemplateResponse> templates) => @<text>
        @foreach (var template in templates)
        {
            <FineRow @key="template.Id" Title="@template.Name" Amount="@template.DefaultAmount" IsChanged="@(template.Id == _changedId)">
                <ChildContent><span>@template.Description</span></ChildContent>
                <Actions>
                    @if (_mayEdit && !template.IsRetired)
                    {
                        <FineButton Text="Edit" About="@template.Name" OnClick="@(() => Edit(template))" />
                    }
                    @if (_mayEdit)
                    {
                        <FineButton Text="@(template.IsRetired ? "Bring back" : "Retire")" About="@template.Name"
                                    OnClick="@(() => SetRetiredAsync(template, !template.IsRetired))" />
                    }
                    @if (_mayDelete)
                    {
                        <FineButton Text="Delete" About="@template.Name" Look="FineButtonLook.Danger"
                                    ReasonId="@(template.HasBeenGiven ? DeleteReasonId : null)" OnClick="@(() => Delete(template))" />
                    }
                </Actions>
            </FineRow>
        }
    </text>;

    [SuppressMessage("Usage", "VSTHRD003:Avoid awaiting foreign Tasks", Justification = "The cascading authentication state is the Blazor way to read the user.")]
    protected override async Task OnInitializedAsync()
    {
        var user = (await AuthenticationState).User;
        _mayEdit = user.HasAnyPermission([Permissions.EditFineTemplates]);
        _mayDelete = user.HasAnyPermission([Permissions.DeleteFineTemplates]);

        await LoadAsync();
    }

    // Rows stay on the page while a later load runs.
    private async Task LoadAsync()
    {
        _hasFailed = false;
        _problem = null;
        StateHasChanged();

        var result = await Executor.ExecuteAsync(ApiName, "ListFineTemplates", FinesApi.ListFineTemplatesAsync, _leaving.Token);

        if (_leaving.IsCancellationRequested)
        {
            return;
        }

        _hasFailed = result.IsError;
        _templates = result.IsError ? null : result.Value.Items;
        StateHasChanged();
    }

    private void Edit(FineTemplateResponse template) => _editing = template;

    private void Delete(FineTemplateResponse template) => _deleting = template;

    private void CloseDialogs()
    {
        _isAdding = false;
        _editing = null;
        _deleting = null;
    }

    private Task ReloadAsync()
    {
        CloseDialogs();
        return LoadAsync();
    }

    private async Task<ErrorOr<Success>> AddAsync(FineTemplateInput input)
    {
        var request = new CreateFineTemplateRequest { FineTemplate = input };
        var added = await Executor.ExecuteAsync(ApiName, "CreateFineTemplate", ct => FinesApi.CreateFineTemplateAsync(request, ct));

        return added.IsError ? added.Errors : await FinishAsync(added.Value.Id, "Fine Added", input.Name + " added to the list.");
    }

    private async Task<ErrorOr<Success>> EditAsync(FineTemplateResponse template, FineTemplateInput input)
    {
        var saved = await UpdateAsync(template, input, template.IsRetired);

        return saved.IsError ? saved : await FinishAsync(template.Id, "Fine Changed", "Changes saved.");
    }

    private async Task<ErrorOr<Success>> DeleteAsync(FineTemplateResponse template)
    {
        var deleted = await Executor.ExecuteAsync(ApiName, "DeleteFineTemplate", ct => FinesApi.DeleteFineTemplateAsync(template.Id, ct));

        return deleted.IsError ? deleted : await FinishAsync(null, "Fine Deleted", template.Name + " deleted from the list.");
    }

    // One press, with no dialog: it can be reversed with the button that takes its place.
    private async Task SetRetiredAsync(FineTemplateResponse template, bool isRetired)
    {
        if (_isRetiring)
        {
            return;
        }

        _isRetiring = true;
        _problem = null;

        var input = new FineTemplateInput { Name = template.Name, Description = template.Description, DefaultAmount = template.DefaultAmount };
        var saved = await UpdateAsync(template, input, isRetired);

        if (saved.IsError)
        {
            _problem = FineSaveProblem.From(saved.FirstError);
        }
        else
        {
            await FinishAsync(template.Id, isRetired ? "Fine Retired" : "Fine Brought Back",
                template.Name + (isRetired ? " can no longer be given." : " can be given again."));
        }

        _isRetiring = false;
    }

    private Task<ErrorOr<Success>> UpdateAsync(FineTemplateResponse template, FineTemplateInput input, bool isRetired)
    {
        var request = new UpdateFineTemplateRequest
        {
            FineTemplateId = template.Id,
            Version = template.Version,
            FineTemplate = input,
            IsRetired = isRetired,
        };

        return Executor.ExecuteAsync(ApiName, "UpdateFineTemplate", ct => FinesApi.UpdateFineTemplateAsync(template.Id, request, ct));
    }

    private async Task<ErrorOr<Success>> FinishAsync(string? changedId, string title, string message)
    {
        _changedId = changedId;
        Toasts.Show(title, message, NotifySeverity.Success);

        if (!_leaving.IsCancellationRequested)
        {
            await ReloadAsync();
        }

        return Result.Success;
    }

    public void Dispose()
    {
        _leaving.Cancel();
        _leaving.Dispose();
    }
}
```

`FineTemplatesPage.razor.css`

```css
.fines-list { margin: 0; padding: 0; list-style: none; }
.fines-empty { margin: 0; padding: 1.5rem 1.125rem; color: var(--neba-gray-600); }
```

`FineTemplateModal.razor`

```razor
@using ErrorOr
@using Neba.Api.Contracts.Fines
@using Neba.Api.Contracts.Fines.ListFineTemplates
@using Neba.Website.Server.Fines

<FineDialog Title="@(Template is null ? "Add a fine" : "Edit fine")" SaveLabel="@(Template is null ? "Add fine" : "Save changes")"
            IsDirty="@_isDirty" OnSaveAsync="SaveAsync" OnClose="OnClose" OnReload="OnReload">
    <FineField InputId="fine-name" Label="Name" Required="true" Problem="@_nameProblem">
        <input id="fine-name" class="neba-input" type="text" autocomplete="off" maxlength="@FineLimits.MaxNameLength"
               aria-invalid="@(_nameProblem is null ? null : "true")"
               aria-describedby="@FineField.DescribedBy("fine-name", null, _nameProblem)"
               @bind="_name" @bind:event="oninput" @bind:after="MarkDirty" />
    </FineField>
    <FineField InputId="fine-description" Label="Description" Required="true" Problem="@_descriptionProblem">
        <textarea id="fine-description" class="neba-textarea" rows="4" maxlength="@FineLimits.MaxDescriptionLength"
                  aria-invalid="@(_descriptionProblem is null ? null : "true")"
                  aria-describedby="@FineField.DescribedBy("fine-description", null, _descriptionProblem)"
                  @bind="_description" @bind:event="oninput" @bind:after="MarkDirty"></textarea>
    </FineField>
    <FineAmountField Id="fine-default-amount" Label="Default amount" Text="@_amountText" TextChanged="ChangeAmount" Problem="@_amountProblem"
                     Hint="@(Template is null ? "Staff can change the amount for each bowler." : "Fines already given keep their name and amount.")" />
</FineDialog>

@code {
    private string _name = string.Empty;
    private string _description = string.Empty;
    private string _amountText = string.Empty;
    private string? _nameProblem;
    private string? _descriptionProblem;
    private string? _amountProblem;
    private bool _isDirty;

    /// <summary>The entry to change, or null to add one.</summary>
    [Parameter]
    public FineTemplateResponse? Template { get; set; }

    /// <summary>The other names in the list. Two fines cannot share one, ignoring case.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyCollection<string> TakenNames { get; set; } = [];

    [Parameter, EditorRequired]
    public Func<FineTemplateInput, Task<ErrorOr<Success>>> OnSaveAsync { get; set; } = default!;

    [Parameter, EditorRequired]
    public EventCallback OnClose { get; set; }

    [Parameter, EditorRequired]
    public EventCallback OnReload { get; set; }

    protected override void OnInitialized()
    {
        if (Template is not null)
        {
            _name = Template.Name;
            _description = Template.Description;
            _amountText = FineDisplay.AmountText(Template.DefaultAmount);
        }
    }

    private void MarkDirty() => _isDirty = true;

    private void ChangeAmount(string text)
    {
        _amountText = text;
        MarkDirty();
    }

    private async Task<ErrorOr<Success>?> SaveAsync()
    {
        _nameProblem = string.IsNullOrWhiteSpace(_name) ? "Enter a name."
            : TakenNames.Contains(_name.Trim(), StringComparer.OrdinalIgnoreCase) ? "The list already has a fine with this name."
            : null;
        _descriptionProblem = string.IsNullOrWhiteSpace(_description) ? "Enter a description." : null;
        var hasAmount = FineDisplay.TryParseAmount(_amountText, out var amount, out _amountProblem);
        StateHasChanged();

        if (_nameProblem is not null || _descriptionProblem is not null || !hasAmount)
        {
            return null;
        }

        return await OnSaveAsync(new() { Name = _name.Trim(), Description = _description.Trim(), DefaultAmount = amount });
    }
}
```

### Existing files to change

`Services/ApiServicesConfiguration.cs`

```csharp
// With the other RegisterApiEndpoint calls. The same fine can be given twice, so a resent POST could charge a bowler twice.
services.RegisterApiEndpoint<IFinesApi>(resilience: DisableUnsafeRetries);

// Added to the end of CarriesPrivateData's answer
|| path.Equals("/fines", StringComparison.OrdinalIgnoreCase)
|| path.StartsWith("/fines/", StringComparison.OrdinalIgnoreCase)
|| IsTournamentFines(path);

// Names beside fines, notes and waive reasons. IFinesApi writes these addresses, so their case is known.
private static bool IsTournamentFines(string path)
    => path.Split('/') is ["", "tournaments", _, "fines" or "outstanding-fines" or "registered-bowlers"];
```

`Tournaments/Portal/TournamentAreas.cs`

```csharp
/// <summary>The value of <c>Permissions.ViewFines.PolicyName</c>, which an attribute cannot read.</summary>
public const string FinesPolicy = "Permission:Fines.View";

public static readonly TournamentArea Fines = new()
{
    Name = "Fines",
    Group = TournamentAreaGroups.Money,
    Path = "fines",
    Icon = "receipt_long",
    Permission = Permissions.ViewFines
};
```

`Tournaments/Portal/TournamentAreaCatalog.cs`: the sidebar keeps its order.

```csharp
private static readonly IReadOnlyCollection<TournamentArea> Registered =
    [TournamentAreas.LanePattern, SampleAreas.LaneAssignments, SampleAreas.Finals, TournamentAreas.Fines, SampleAreas.Reports];
```

If #367 is already on the base branch, `LaneAssignments` is in `TournamentAreas` by then. Keep its version and change only the Fines entry.

`Tournaments/Portal/Samples/`: delete `FinesSample.razor`. In `SampleAreas.cs`, delete `Fines` and take it out of `All`, which only the tests still read.

`Management/ManagementModuleCatalog.cs`: `BowlerAddressesModule.Module, MembershipModule.Module, FinesModule.Module, BowlingCentersModule.Module, …`

`Management/ManagementPortalConfiguration.cs`, after `BowlerAddressWaitingWork`:

```csharp
services.AddScoped<IWaitingWorkSource, FinesWaitingWork>();
```

### Mockups

In `docs/plans/mockups/fines/`. Open them in a browser. The purple bar changes the tournament's status, the permissions and what the next save does; it is not part of the design. `fines.css` and `fines.js` are shared by all four.

| File | Shows |
| --- | --- |
| `tournament-fines-1.html` | **Chosen 2026-12-24.** Tournament Portal, version 1: every unpaid fine in one list, with its actions on the row |
| `tournament-fines-2.html` | Not chosen, kept as a record. Do not build it. Tournament Portal, version 2: who owes, with a search, and the chosen bowler's fines beside it |
| `management-fines.html` | Management Portal, a year of fines |
| `fine-list.html` | Management Portal, the list of fines |

The dialogs (give, change, mark paid, waive, delete, undo, add and edit) open from the buttons.

Where the code and a mockup differ, the code is right:
- The line about fines from other tournaments shows only when the list has one.
- The delete and undo questions put the bowler and the fine's name in brackets, because "Pell, Marcus's" reads badly.
- A bowler found with **Search all bowlers** shows as "Marcus Pell" in the dialog and the toast, because that search returns display names. The list always says "Pell, Marcus".
- After someone else changes the fine, the save button stays on. The API refuses a second try too.
- Small differences in toast text, capital letters and where focus lands are not listed.
- **Reload** also shows when the API refuses a save with a 409. See "Unsaved input and failed saves".

### Unsaved input and failed saves

`FineDialog` and `ConfirmFineModal` do all of this. Each dialog asks before it closes with unsaved input.

| The API's answer | The dialog says | Reload | Save again |
| --- | --- | --- | --- |
| 400 or 422 | The API's reason | No | Yes |
| 409 | The API's reason | Yes | Yes |
| 404 | "This is no longer there. Reload to see what changed." | Yes | No |
| 403 | "You do not have permission to do this." | No | Yes |
| 429 | The API's reason | No | Yes |
| No answer, or a 5xx | "This may or may not have been saved. Reload and check the list." | Yes | No |

- What was typed stays in every case. **Reload** closes the dialog and loads the lists again.
- One rule covers every 409, because `ApiExecutor` passes on the API's text but not its error code. Saving again after someone else's change is safe: the version is old, so the API refuses it again.
- After "may or may not have been saved", Cancel also loads the lists again. The same fine can be given twice, so a second try could charge a bowler twice.

### Tests

**bUnit and unit** (`tests/Neba.Website.Tests`, `StubApiResponse<T>`, strict mocks)

| Test class | Covers |
| --- | --- |
| `FineDisplayTests` | Money, plurals, and each rule for an amount |
| `FineSaveProblemTests` | Each row of the table in "Unsaved input and failed saves" |
| `FineDialogTests`, `ConfirmFineModalTests` | Busy while saving; the failed save; Reload; Cancel after no answer loads again; asks before closing |
| `FineButtonTests` | Off: ignores the click and points at the reason |
| `TournamentFineTextTests` | Given here, on a squad and elsewhere; paid on a squad, in the finals, elsewhere and between tournaments; waived |
| `PortalSquadTests` | Numbers and clock times from the API's squads, in summer and in winter |
| `TournamentFineRulesTests` | Every status, and the day before, on and after the start, for giving, paying and undoing |
| `TournamentFineListsTests` | A fine in both API lists shows once; each fine lands in the right list |
| `TournamentFinesTests` | Rows; which buttons show for each permission; a fine from elsewhere offers only Mark paid; the blocked reason; each save sends the right request and reloads; load failure; an address with the ID in lower case |
| `FineFormModalTests` | The amount fills from the fine chosen; a typed amount stays until another fine is chosen; going back to the original fine brings its amount back; a retired fine stays when changing; required fields; registered bowlers are not asked for when changing |
| `FineBowlerFieldTests` | Registered bowlers, then the search of all bowlers; focus stays in the field after each choice |
| `MarkFinePaidModalTests` | The starting date for a squad, for Finals during and after, and with no squads; squad or Finals required |
| `WaiveFineModalTests`, `FineTemplateModalTests` | Required fields and limits; a name already in the list, in any case, is refused before it is sent |
| `FinesPageTests`, `FineListQueryTests` | Address read and written; "From every year"; paging; Undo only with no tournament |
| `FineTemplatesPageTests` | Buttons by permission; Delete off with its reason; retire and bring back |
| `FinesWaitingWorkTests` | Count, words for one and many, link, API error |
| `ApiServicesConfigurationTests` | No resend of a POST; each private path is cleared |

Take the `FinesSample` line out of `SamplePageTests`. `SampleAreasTests`, `TournamentPortalPipelineTests` and `TournamentPortalNoAccessTests` need no change: they use the address only. Update the module catalog and lock tests for the new module.

**Playwright** (`tests/e2e`)

- `TournamentFines.spec.ts`: give a fine, mark it paid, undo it; change, waive with a reason, delete; the "search all bowlers" path; a complete tournament with Mark paid off and its reason; the unsaved input prompt; phone width with no sideways scroll; no access without the permission.
- `ManagementFines.spec.ts`: filter and year in the address and after Back; mark paid with a date; the link to the tournament; add, edit, retire and delete in the list of fines; Home's line opens the unpaid list.
- `TournamentPortal.spec.ts`: it opens the Fines sample today. Sign in with `Fines.View` as well.
- `mock-api/mock-fines.ts` (new): every fines route, plus `GET /tournaments/{id}/squads`. The portal spec gives each browser project its own tournaments and year. The Management page's years start at 2026, so its spec shares one set behind `useMockLock`. Refusals use 4xx.

### Docs

- `docs/help/tournament-fines.md`: give, mark paid, change, waive, delete and undo, and what each tournament status allows.
- `docs/help/manage-fines.md`: the year's list, a payment between tournaments, and the list of fines.
- `docs/help/management-portal.md`: the Home line and the new sidebar entry.
- `docs/architecture/management-portal.md`: it says the same action never lives in two places. Add this exception: a payment at a tournament is recorded in the Tournament Portal, and one between tournaments in the Management Portal. Also add the list of fines, a handful of rows, as an accepted exception to "Paged from day one".
- `docs/policies/can-access-tournament-portal.md`: a row for Fines, which `Fines.View` opens.
- `README.md`: fines in the feature list.
- Screenshots: `tests/e2e/docs-screenshots/fines.spec.ts`.

### Not checked

- Nothing in this phase has been compiled, and no page has run. The mockups were looked at in a browser at 1280, 820 and 390 pixels.
- Whether `NebaDateInput` works outside an `EditForm`. `NebaDateTimeInput` does, on the Lane Pattern page, and both derive from `InputBase`.
- `NebaModal` lays its body out as a flex column, and the mockups do not. Compare the spacing in each dialog.
- Checked during commit 18: focus in the bowler field on opening **Give a fine** opened its list over **Search all bowlers**, so that dialog now leaves focus on itself.

## Commit plan

*Confirmed 2026-12-24.* Twenty commits, in this order. Each one builds and passes its own tests. Each holds its code, its tests and the factories those tests need.

The order settles four things:
- The table exists before anything writes to it, and a tournament with fines is refused deletion in the commit right after the table arrives.
- The e2e mock answers the fines routes before any page asks. Home asks for the count of unpaid fines as soon as commit 14 lands, and every spec that opens Home would show an error without it.
- The Management Portal comes before the Tournament Portal. Its rows link to `/tournaments/{id}/portal/fines`, where the sample page answers until commit 18. The other way round, the link to the Management Portal would lead nowhere.
- The page for the list of fines comes after the Fines page it belongs to. Commit 15 adds the **List of fines** link, so commit 14 leaves it out.

### API

1. **Add the fines plan and mockups**
   - Why: the rest of the branch is built from them.
   - Files: `docs/plans/fines.md`, `docs/plans/mockups/fines/`.
2. **List a tournament's squads**
   - Why: a complete tournament's squads are in no other public answer. It stands alone so that this branch or #367 can drop it when the other merges first. Skip it if the base branch already has it.
   - Files: "Tournament squads (shared with #367)": `SquadResponse.cs`, `ITournamentsApi.cs`, `Features/Tournaments/ListSquads/`.
3. **Add fines to the domain**
   - Why: the rules for giving, paying and waiving can be read and tested with no database.
   - Files: everything under "Domain", with `FineLimits.cs`; `FineTemplateFactory`, `FineTournamentFactsFactory`, `BowlerFineFactory`; the three `Domain/` test classes; `docs/ubiquitous-language.md`.
4. **Store fines and the starting list**
   - Why: one migration, so the tables and the four fines arrive together. The audit list goes with it, so no fine is ever saved without a record of who did it.
   - Files: the two configurations, `AppDbContext`, migration `AddFines`, `AuditingConfiguration`; `BowlerFineConfigurationTests`, `AddFinesMigrationTests`, `BowlerForeignKeyInventoryTests`, `AuditClassificationInventoryTests`.
5. **Refuse to delete a tournament that has fines**
   - Why: the new foreign keys would turn that delete into a 500.
   - Files: `DeleteTournamentCommandHandler`, `TournamentErrors`, `DeleteTournamentCommandHandlerTests`, `docs/help/delete-tournament.md`.
6. **Add the fines permissions**
   - Why: every endpoint after this needs one.
   - Files: `Permission.cs`, `SecurityRoleSeeder`, `SecurityRoleSeederTests`, `docs/policies/README.md`, `docs/go-live/v1.6.0.md`.
7. **Let staff change the list of fines through the API**
   - Why: the smallest full slice, and it brings the pieces the later endpoints share.
   - Files: `FineSaves`, `FineRequestRules`, `FineResultSender`, `FineTemplatesEndpointGroup`; `ListFineTemplates`, `CreateFineTemplate`, `UpdateFineTemplate`, `DeleteFineTemplate`; their contracts and the start of `IFinesApi`.
8. **List bowler fines through the API**
   - Why: reading lands before writing, so the one projection behind all three lists is reviewed alone.
   - Files: `FinesEndpointGroup`, `BowlerFineDto`, `BowlerFineQueries`, `BowlerFineMapping`; `ListTournamentFines`, `ListOutstandingFines`, `ListRegisteredBowlers`, `ListFines`, `GetFineCounts`; `BowlerFineResponse`, `FineStatusValues` and the other contracts; `IFinesApi`; the `ListRegisteredBowlers` row in `docs/learnings/backend.md`.
9. **Give, change, waive and delete a fine through the API**
   - Why: everything that decides what a bowler owes.
   - Files: `FineTournamentReader`; `GiveFine`, `EditFine`, `WaiveFine`, `DeleteFine`; `BowlerFineInput` and the other contracts; `IFinesApi`; the `GiveFine` row in `docs/learnings/backend.md`.
10. **Record and undo a fine's payment through the API**
    - Why: this is the money, and the rule that a complete tournament's income never changes. It deserves its own review.
    - Files: `RecordFinePayment`, `UndoFinePayment`; their contracts; `IFinesApi`.

### Website

11. **Connect the website to the fines API**
    - Why: no fine is ever sent twice, and no name or note reaches an error log. Both hold before the first page exists.
    - Files: `ApiServicesConfiguration.cs`, `ApiServicesConfigurationTests`.
12. **Answer the fines routes in the e2e mock API**
    - Why: Home and every fines page call these routes, so the answers come first.
    - Files: `tests/e2e/mock-api/mock-fines.ts`, `mock-api-server.ts`, with `GET /tournaments/{id}/squads`.
13. **Add the parts the fines pages share**
    - Why: both portals use the same dialogs, rows and answers to a failed save.
    - Files: everything in "Shared pieces (`Fines/`)" of Phase 2, with its tests: `FineDisplayTests`, `FineSaveProblemTests`, `FineDialogTests`, `ConfirmFineModalTests`, `FineButtonTests`, `MarkFinePaidModalTests`.
14. **Add the Fines page to the Management Portal**
    - Why: a year of fines, payments between tournaments, and Home's count of unpaid fines.
    - Files: `FinesModule.cs`, `FinesWaitingWork.cs`, `FineListQuery.cs`, `FinesPage.razor` with its `.cs` and `.css`; `ManagementModuleCatalog.cs`, `ManagementPortalConfiguration.cs`; `TournamentAreas.cs` (`Fines` and `FinesPolicy`, not yet in the catalog); `FinesPageTests`, `FineListQueryTests`, `FinesWaitingWorkTests`, the module catalog and lock tests; the page's half of `ManagementFines.spec.ts`, without the link to the tournament, which needs another permission until commit 18; `docs/architecture/management-portal.md`.
15. **Add the List of Fines page**
    - Why: a new fine or a changed default no longer waits for a release.
    - Files: `FineTemplatesPage.razor` with its `.css`, `FineTemplateModal.razor`, the header link in `FinesPage.razor`; `FineTemplatesPageTests`, `FineTemplateModalTests`; the rest of `ManagementFines.spec.ts`; the paging exception in `docs/architecture/management-portal.md`.
16. **Work out what a tournament's fines page shows**
    - Why: which actions a tournament's status blocks, tested with no page around it.
    - Files: `PortalSquad.cs`, `TournamentFineRules.cs`, `TournamentFineLists.cs`, `TournamentFineText.cs`, and a test class for each.
17. **Add the dialogs to give, change and waive a fine**
    - Why: the largest form in the feature, reviewed apart from the page that opens it.
    - Files: `FineFormEntry.cs`, `FineBowler.cs`, `FineBowlerField.razor`, `FineFormModal.razor`, `WaiveFineModal.razor` with their `.css`; `FineBowlerFieldTests`, `FineFormModalTests`, `WaiveFineModalTests`.
18. **Replace the sample Fines page in the Tournament Portal**
    - Why: the real page takes the sample's address and its place in the sidebar in one step.
    - Files: `TournamentFines.razor` with its `.cs` and `.css`, `TournamentAreaCatalog.cs`, `Samples/FinesSample.razor` (deleted), `Samples/SampleAreas.cs`; `TournamentFinesTests`, `SamplePageTests`; `TournamentFines.spec.ts`, `TournamentPortal.spec.ts`, and the link to the tournament in `ManagementFines.spec.ts`; `docs/policies/can-access-tournament-portal.md`, `docs/design/tournament-portal/README.md`.
19. **Write the help pages for fines**
    - Why: the screenshots need both portals finished.
    - Files: `docs/help/tournament-fines.md`, `manage-fines.md`, `management-portal.md` and their images; `tests/e2e/docs-screenshots/fines.spec.ts`; `README.md`.
20. **Run dotnet format**
    - Run `dotnet format` at the repo root and commit the files it changed, by name. If nothing changed, there is no commit. CI fails a pull request that is not formatted.
