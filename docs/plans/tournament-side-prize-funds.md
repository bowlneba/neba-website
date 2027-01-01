# Tournament side prize funds (#411)

A singles tournament can have one or more side prize funds: extra money that only some of its bowlers can win, paid apart from the regular prize fund. The use case that drives it is the youth prize fund. Staff set each fund up and pick its winners in the Tournament Portal, and the website advertises it and shows the results.

## Implementing this plan

Build this in one session, with no subagents. The work is issue #411, on branch `411-feature-tournament-portal-youth-prize-fund`; the pull request goes to `release/v1.6.0`. This file is about 1,500 lines: do not read it whole.

**Read first, in order:** this section; "Decisions locked in during scoping" (with its screen flow and defaults); "Commit plan"; then only the sections your commit needs.

**When two parts disagree:** decisions, then code drafts, then mockups (except layout), then issue #411 and older docs. The repo wins over the plan on an existing name: use it and fix the plan.

**State of the drafts:** nothing has been compiled or run, and no migration generated. Some bodies are described in a comment, not written (API calls in the pages, repeated form code, `FundForm.From`, the eviction calls). Write those from the named existing file.

**For each commit:**
1. Read its entry in the commit plan and the sections in the table below.
2. Make the changes and their tests.
3. Run `dotnet build`, then the whole of each test project the commit touches (`dotnet test --project tests/Neba.Api.Tests`, `dotnet test --project tests/Neba.Website.Tests`). Do not filter by component: tests this work breaks carry other traits. Run the Playwright specs the commit touches with `npm run test:e2e`. Show failures, not whole logs.
4. If the code had to differ from the plan, update the plan.
5. Stage files by name, commit with the entry's subject and the session's attribution lines, and tick its box.

Run the full suite once, after commit 15.

**Do not:** spawn subagents; add a feature flag; change the management software; support team events; add side fund money to Added Money; show a sponsor's amount on the sponsor page; allow a typed money source; change how side cuts work out age; load past funds; build the financial report (#318).

**Before specific commits:**
- Commit 1: check the branch is up to date with `release/v1.6.0`.
- Commit 5: `dotnet ef` needs the local stack's database settings (`.claude/skills/add-ef-migration`).
- Commit 7: ImageSharp needs `sixlabors.lic` only for Release builds.
- Commit 15: screenshots need the app running (`.claude/skills/help-documentation`).

**Commit to section map** (headings as written below):

| Commit | Sections |
| --- | --- |
| 1 | None |
| 2 | Sponsor page cache fix |
| 3 | Permission (Phase 1); the policy row under Docs (Phase 2) |
| 4 | Domain; Tests (Phase 1) |
| 5 | Database; Tests (Phase 1) |
| 6 | Money readers; Staff earnings (Phase 2); E2E mock |
| 7 | Money readers (the prize list copies) |
| 8 | Contracts; Use cases; Public reads (the `EditTournament` bullet only); Tests (Phase 1) |
| 9 | Use cases (SaveWinners); Domain (`ReplaceWinners`) |
| 10 | Area and API client; Styles; Shared text; Portal (list, `FundForm`, preview, components, fund page); Tests (Phase 2); `portal.html` |
| 11 | Portal (`SidePrizeFundWinnersPage`); Styles; Tests (Phase 2); `portal.html` |
| 12 | Public reads; E2E mock |
| 13 | Public website (view models, sources, notice, results, `LanesAndScores`); Styles; Tests (Phase 2); `detail-a.html` |
| 14 | Public website (cards, `SponsorDetail`); Styles; Tests (Phase 2); `listings.html` |
| 15 | Docs |
| 16 | None |

**Mockups:** `docs/plans/mockups/tournament-side-prize-funds/`: `portal.html` (commits 10 and 11), `detail-a.html` (commit 13, the chosen option), `listings.html` (commit 14).

**Progress:** resume at the first unticked box.

- [x] 1. Add the side prize fund plan
- [x] 2. Clear the sponsor page cache when sponsorships change
- [x] 3. Add the Manage Side Prize Funds permission
- [x] 4. Add the side prize fund domain
- [ ] 5. Add the side prize fund tables
- [ ] 6. Count side fund money in earnings and season stats
- [ ] 7. Print side fund winners on the prize list
- [ ] 8. Add the endpoints that set up side prize funds
- [ ] 9. Add the endpoint that saves side fund winners
- [ ] 10. Add the Side Prize Funds list and fund form to the Tournament Portal
- [ ] 11. Add the side fund winners page
- [ ] 12. Return side prize funds on public tournament and sponsor reads
- [ ] 13. Show side prize funds on the tournament page
- [ ] 14. Show side prize funds on tournament cards and sponsor pages
- [ ] 15. Document side prize funds
- [ ] 16. Run dotnet format

Tick a subject here and in "Commit plan" together.

## Decisions locked in during scoping

Confirmed by the product owner on 2026-12-31. Where these differ from issue #411, these **supersede** it.

### The fund

- A general **side prize fund**, not a youth-only fund. *Supersedes* #411's "youth prize fund".
- A tournament has any number of funds. *Supersedes* #411's "none or one".
- **Singles only** (`TournamentType.TeamSize == 1`) for now.
- Each fund has its own rules: a name, optional minimum age, optional maximum age, optional gender. No groups or And/Or. It does not use the side cut definitions.
- **Ages:** maximum age counts on the tournament's **start date**, minimum age on its **end date**. A youth who turns 18 during the event can still win; a bowler who turns 50 during it can win a senior fund. Side cuts keep their own rule (age on the squad's date) and are not changed.
- The screen has a **Who can win** panel, like **Who goes where** on Side Cuts: each kind of bowler by age band and gender, and whether it can win.
- Money is any number of sponsor lines, each a sponsor picked from the list and an amount, plus one fixed **NEBA** amount (blank means none). No typed sources. Sponsors are optional, and there can be several. (2026-12-31, *supersedes* #411's money "added by anyone else" and Q8's named sources.)
- The tournament page shows each sponsor's amount and NEBA's.
- A sponsor line **points at a `Sponsor` record**, so the sponsor's page lists it beside their tournament sponsorships, **without the amount**. A fund sponsor need not be a tournament sponsor.
- A fund's money is **not** part of the tournament's Added Money. It shows on its own. *Supersedes* #411's "counts as that sponsor's added money".
- Staff can create or change a fund at any tournament status, Completed included.

### Winners and money

- **The places must add up exactly to the fund's money** (sponsors plus NEBA), and a fund needs money above zero, or it cannot be saved (2026-12-31, *supersedes* the earlier warning). Winners may still be paid less (too few eligible) or a few dollars more (tie shares round up); the winners page warns on a difference and saves.
- Ranked by **final standing** (`TournamentResult.Place`, finals and match play included) among eligible bowlers. Staff set the places and amounts for each fund.
- The page suggests winners; staff can change any of them.
- Ties: the amounts for the places the tied bowlers cover are added and split, each share rounded up to a whole dollar.
- Fewer eligible bowlers than places: the rest stays unpaid. The website does not decide where it goes.
- Winners can be saved once the tournament is Completed or Truncated and has results. A cancelled tournament pays nothing.
- SMART: the same rule as other side prizes. The box starts ticked for a winner under 18 on the end date. SMART money counts in season winnings, not in 1099 earnings.
- No loading of past funds. No change to the management software.

### Permission

- New permission `Tournaments.ManageSideFunds`, "Manage side prize funds", held by Admin, Webmaster, Manager and Tournament Director. It covers setting up funds and saving winners.

### Sponsor page cache (existing bug, fixed in this branch)

The sponsor page is cached for 30 days and nothing on the tournament side clears it. Add, remove and amount change of a tournament sponsor, and tournament edit and delete, leave it stale.

### Quality targets

- One tournament at a time, a few funds, at most tens of bowlers in a fund. No paging.
- Public tournament and sponsor reads stay cached; a fund change clears them.
- Two staff at once: last save wins.
- Public pages show a fund's name, rules, money, sponsors and winners, never a bowler's age or birth date. Changes are audited.
- A refused save changes nothing.
- Kept as long as tournament results are.

### Confirmed screen flow

1. **Portal, Side Prize Funds page** (singles only): the funds with who can win and total; **Add fund**.
2. **Set up a fund:** name and rules, money lines, places and amounts, the **Who can win** panel. Places must add up to the money.
3. **Winners:** once results arrive, suggested from final standing, with SMART ticks.
4. **Remove a fund:** a confirmation that names any saved winners it will drop.
5. **Tournament detail page:** a block for each fund (name, total, who can win, places, sponsors with links) as soon as it is saved.
6. **Tournament list:** upcoming tournaments get a short line, for example "Youth Prize Fund $1,000, sponsored by Acme". Past tournaments do not.
7. **Results:** winners show in the same switch as **Results** and **Squad scores**, one view for each fund (2026-12-31).
8. **Prize list PDFs:** a section for each fund on both copies. Changing winners marks the saved copies out of date.
9. **Earnings:** fund cash shows in season winnings and 1099 earnings, except SMART money in 1099.

### Defaults taken (correct any that are wrong)

- A fund needs at least one rule (age or gender). Without one it would be part of the regular prize fund.
- Fund names are unique within a tournament.
- One money line for each sponsor in a fund.
- A bowler with no birth date (for an age rule) or no gender (for a gender rule) cannot be assigned. The page names them so staff can fix the record.
- A bowler can win from several funds, and a fund prize as well as a regular or other side prize.
- A tournament with funds cannot be changed to a team type until the funds are removed.

## Phase 1: API

Namespaces follow folders. `T` = `src/Neba.Api/Features/Tournaments`. Nothing below has been compiled.

### Domain (`T/Domain`)

IDs, each in its own file:

```csharp
[StronglyTypedId("ulid-full")] public readonly partial struct SidePrizeFundId;
[StronglyTypedId("ulid-full")] public readonly partial struct SidePrizeFundContributionId;
[StronglyTypedId("ulid-full")] public readonly partial struct SidePrizeFundPlaceId;
[StronglyTypedId("ulid-full")] public readonly partial struct SidePrizeFundWinnerId;
```

Inputs:

```csharp
public sealed record SidePrizeFundDefinition(
    string Name, int? MinimumAge, int? MaximumAge, Gender? Gender,
    decimal NebaMoney,
    IReadOnlyCollection<SidePrizeFundContributionDefinition> Contributions,
    IReadOnlyCollection<SidePrizeFundPlaceDefinition> Places);

public sealed record SidePrizeFundContributionDefinition(SponsorId SponsorId, decimal Amount);
public sealed record SidePrizeFundPlaceDefinition(int Place, decimal Amount);
public sealed record SidePrizeFundWinnerDefinition(BowlerId BowlerId, int Place, decimal Amount, bool IsScholarship);

public sealed record SidePrizeFundBowler(Gender? Gender, DateOnly? DateOfBirth, int ResultPlace);

public sealed record SidePrizeFundFacts(
    TournamentType TournamentType, TournamentStatus Status, DateTimeOffset? ResultsRecordedAt,
    DateOnly StartDate, DateOnly EndDate, IReadOnlyDictionary<BowlerId, SidePrizeFundBowler> Bowlers);
```

`SidePrizeFundBowler` comes from `TournamentResult`, which ranks every bowler (see its `Place` comment), so no score reading is needed. A bowler the results sync skipped has no result and cannot be picked.

`SidePrizeFund.cs`:

```csharp
/// <summary>Extra money for a tournament that only some of its bowlers can win.</summary>
public sealed class SidePrizeFund : AggregateRoot
{
    public const int MaximumNameLength = 100;
    public const decimal MaximumAmount = 99_999.99m;

    private readonly List<SidePrizeFundContribution> _contributions = [];
    private readonly List<SidePrizeFundPlace> _places = [];
    private readonly List<SidePrizeFundWinner> _winners = [];

    private SidePrizeFund() { }

    public SidePrizeFundId Id { get; private init; }
    public TournamentId TournamentId { get; private init; }
    public string Name { get; private set; } = string.Empty;
    public int? MinimumAge { get; private set; }
    public int? MaximumAge { get; private set; }
    public Gender? Gender { get; private set; }
    public decimal NebaMoney { get; private set; }

    public IReadOnlyCollection<SidePrizeFundContribution> Contributions => _contributions;
    public IReadOnlyCollection<SidePrizeFundPlace> Places => _places;
    public IReadOnlyCollection<SidePrizeFundWinner> Winners => _winners;

    public decimal Total => NebaMoney + _contributions.Sum(c => c.Amount);

    public static ErrorOr<SidePrizeFund> Create(
        TournamentId tournamentId, TournamentType tournamentType, SidePrizeFundDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(tournamentType);
        ArgumentNullException.ThrowIfNull(definition);

        if (tournamentType.TeamSize > 1)
        {
            return SidePrizeFundErrors.SinglesOnly;
        }

        var fund = new SidePrizeFund { Id = SidePrizeFundId.New(), TournamentId = tournamentId };
        var set = fund.Update(definition);

        return set.IsError ? set.Errors : fund;
    }

    /// <summary>Replaces the name, rules, money and places. Winners stay.</summary>
    public ErrorOr<Success> Update(SidePrizeFundDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var checkedDefinition = Check(definition);
        if (checkedDefinition.IsError)
        {
            return checkedDefinition.Errors;
        }

        Name = definition.Name.Trim();
        MinimumAge = definition.MinimumAge;
        MaximumAge = definition.MaximumAge;
        Gender = definition.Gender;
        NebaMoney = definition.NebaMoney;

        // Rows that stay keep their id, so no unique key is deleted and inserted in one save.
        _contributions.RemoveAll(old => !definition.Contributions.Any(d => d.SponsorId == old.SponsorId));
        foreach (var d in definition.Contributions)
        {
            if (_contributions.Find(c => c.SponsorId == d.SponsorId) is { } existing)
            {
                existing.Set(d.Amount);
            }
            else
            {
                _contributions.Add(SidePrizeFundContribution.Create(d));
            }
        }

        _places.RemoveAll(old => !definition.Places.Any(d => d.Place == old.Place));
        foreach (var d in definition.Places)
        {
            if (_places.Find(p => p.Place == d.Place) is { } existing)
            {
                existing.Set(d.Amount);
            }
            else
            {
                _places.Add(SidePrizeFundPlace.Create(d));
            }
        }

        return Result.Success;
    }

    /// <summary>
    /// Maximum age counts on the start date and minimum age on the end date, so a birthday during the
    /// tournament never shuts a bowler out. Null when the bowler's record lacks what is needed to tell.
    /// </summary>
    public bool? IsEligible(Gender? gender, DateOnly? dateOfBirth, DateOnly startDate, DateOnly endDate)
    {
        bool? genderFits = Gender is null ? true : gender is null ? null : gender == Gender;

        bool? ageFits = MinimumAge is null && MaximumAge is null
            ? true
            : dateOfBirth is { } born
                ? (MinimumAge is not { } min || born.AddYears(min) <= endDate)
                    && (MaximumAge is not { } max || born.AddYears(max + 1) > startDate)
                : null;

        // One false settles it; otherwise one unknown leaves it unknown.
        return genderFits == false || ageFits == false ? false : genderFits & ageFits;
    }

    internal ErrorOr<Success> ReplaceWinners(
        IReadOnlyCollection<SidePrizeFundWinnerDefinition> definitions, SidePrizeFundFacts facts)
    {
        if (facts.TournamentType.TeamSize > 1)
        {
            return SidePrizeFundErrors.SinglesOnly;
        }

        if (!TournamentPrizeList.IsOpen(facts.Status, facts.ResultsRecordedAt))
        {
            return SidePrizeFundErrors.NotOpen;
        }

        if (definitions.DistinctBy(d => d.BowlerId).Count() != definitions.Count)
        {
            return SidePrizeFundErrors.DuplicateWinner;
        }

        foreach (var d in definitions)
        {
            var checkedWinner = CheckWinner(d, facts);
            if (checkedWinner.IsError)
            {
                return checkedWinner.Errors;
            }
        }

        var before = Cash();

        _winners.RemoveAll(old => !definitions.Any(d => d.BowlerId == old.BowlerId));
        foreach (var d in definitions)
        {
            if (_winners.Find(w => w.BowlerId == d.BowlerId) is { } existing)
            {
                existing.Set(d);
            }
            else
            {
                _winners.Add(SidePrizeFundWinner.Create(d));
            }
        }

        if (!before.SequenceEqual(Cash()))
        {
            AddDomainEvent(new SidePrizeCashChanged { TournamentId = TournamentId });
        }

        return Result.Success;
    }

    /// <summary>Call before removing the fund, so paid cash leaves the season's winnings.</summary>
    internal void PrepareRemoval()
    {
        if (_winners.Count > 0)
        {
            AddDomainEvent(new SidePrizeCashChanged { TournamentId = TournamentId });
        }
    }

    private ErrorOr<Success> CheckWinner(SidePrizeFundWinnerDefinition d, SidePrizeFundFacts facts)
    {
        if (!facts.Bowlers.TryGetValue(d.BowlerId, out var bowler))
        {
            return SidePrizeFundErrors.NotInTournament;
        }

        if (IsEligible(bowler.Gender, bowler.DateOfBirth, facts.StartDate, facts.EndDate) != true)
        {
            return SidePrizeFundErrors.NotEligible;
        }

        if (d.Place < 1)
        {
            return SidePrizeFundErrors.PlaceInvalid;
        }

        if (d.Amount is <= 0 or > MaximumAmount)
        {
            return SidePrizeFundErrors.AmountInvalid;
        }

        return d.IsScholarship && !TournamentResult.AllowsScholarship(bowler.DateOfBirth, facts.EndDate.Year)
            ? TournamentResultErrors.ScholarshipNotAllowed
            : Result.Success;
    }

    private static ErrorOr<Success> Check(SidePrizeFundDefinition d)
    {
        var name = d.Name?.Trim();

        if (string.IsNullOrEmpty(name) || name.Length > MaximumNameLength)
        {
            return SidePrizeFundErrors.NameInvalid;
        }

        if (d.MinimumAge is null && d.MaximumAge is null && d.Gender is null)
        {
            return SidePrizeFundErrors.RuleRequired;
        }

        if (d.MinimumAge <= 0 || d.MaximumAge <= 0 || d.MinimumAge > d.MaximumAge)
        {
            return SidePrizeFundErrors.AgeRangeInvalid;
        }

        if (d.Contributions.DistinctBy(c => c.SponsorId).Count() != d.Contributions.Count)
        {
            return SidePrizeFundErrors.DuplicateSponsor;
        }

        if (d.NebaMoney is < 0 or > MaximumAmount)
        {
            return SidePrizeFundErrors.AmountInvalid;
        }

        if (d.Contributions.Select(c => c.Amount).Concat(d.Places.Select(p => p.Amount))
            .Any(amount => amount is <= 0 or > MaximumAmount))
        {
            return SidePrizeFundErrors.AmountInvalid;
        }

        if (!d.Places.Select(p => p.Place).Order().SequenceEqual(Enumerable.Range(1, d.Places.Count)))
        {
            return SidePrizeFundErrors.PlacesNotConsecutive;
        }

        var money = d.NebaMoney + d.Contributions.Sum(c => c.Amount);

        return money > 0 && d.Places.Sum(p => p.Amount) == money
            ? Result.Success
            : SidePrizeFundErrors.PlacesMustEqualMoney;
    }

    private List<(string Bowler, decimal Amount, bool Scholarship)> Cash()
        => [.. _winners.Select(w => (w.BowlerId.ToString(), w.Amount, w.IsScholarship)).Order()];
}
```

`SidePrizeFundChildren`: one file each.

```csharp
public sealed class SidePrizeFundContribution
{
    public required SidePrizeFundContributionId Id { get; init; }
    public required SponsorId SponsorId { get; init; }
    internal Sponsor Sponsor { get; init; } = null!;
    public decimal Amount { get; private set; }

    internal static SidePrizeFundContribution Create(SidePrizeFundContributionDefinition d)
    {
        var line = new SidePrizeFundContribution { Id = SidePrizeFundContributionId.New(), SponsorId = d.SponsorId };
        line.Set(d.Amount);
        return line;
    }

    internal void Set(decimal amount) => Amount = amount;
}

public sealed class SidePrizeFundPlace
{
    public required SidePrizeFundPlaceId Id { get; init; }
    public required int Place { get; init; }
    public decimal Amount { get; private set; }

    internal static SidePrizeFundPlace Create(SidePrizeFundPlaceDefinition d)
    {
        var place = new SidePrizeFundPlace { Id = SidePrizeFundPlaceId.New(), Place = d.Place };
        place.Set(d.Amount);
        return place;
    }

    internal void Set(decimal amount) => Amount = amount;
}

public sealed class SidePrizeFundWinner
{
    public required SidePrizeFundWinnerId Id { get; init; }
    public required BowlerId BowlerId { get; init; }
    internal Bowler Bowler { get; init; } = null!;
    public int Place { get; private set; }
    public decimal Amount { get; private set; }
    public bool IsScholarship { get; private set; }

    internal static SidePrizeFundWinner Create(SidePrizeFundWinnerDefinition d)
    {
        var winner = new SidePrizeFundWinner { Id = SidePrizeFundWinnerId.New(), BowlerId = d.BowlerId };
        winner.Set(d);
        return winner;
    }

    internal void Set(SidePrizeFundWinnerDefinition d)
    {
        Place = d.Place;
        Amount = d.Amount;
        IsScholarship = d.IsScholarship;
    }
}
```

The aggregate checks every child value before it builds one, so the child factories do not return errors. This departs from the `ErrorOr<T> Create` rule in CLAUDE.md: move the per-child checks into the factories if review wants the rule followed to the letter.

`SidePrizeFundSuggester.cs`:

```csharp
internal static class SidePrizeFundSuggester
{
    public static IReadOnlyList<SidePrizeFundWinnerDefinition> Suggest(SidePrizeFund fund, SidePrizeFundFacts facts)
    {
        var amounts = fund.Places.ToDictionary(p => p.Place, p => p.Amount);
        var winners = new List<SidePrizeFundWinnerDefinition>();
        var next = 1;

        var ties = facts.Bowlers
            .Where(b => fund.IsEligible(b.Value.Gender, b.Value.DateOfBirth, facts.StartDate, facts.EndDate) == true)
            .GroupBy(b => b.Value.ResultPlace)
            .OrderBy(g => g.Key);

        foreach (var tie in ties)
        {
            var money = Enumerable.Range(next, tie.Count()).Sum(place => amounts.GetValueOrDefault(place));
            if (money == 0)
            {
                break;
            }

            // Only a split rounds, so a sole winner of a place with cents is paid exactly that.
            var share = tie.Count() == 1 ? money : TournamentPrizeList.Share(money, tie.Count());
            winners.AddRange(tie.Select(b => new SidePrizeFundWinnerDefinition(
                b.Key, next, share, b.Value.DateOfBirth is { } born && born.AddYears(18) > facts.EndDate)));
            next += tie.Count();
        }

        return winners;
    }
}
```

`SidePrizeFundErrors.cs`, codes `SidePrizeFund.{Name}`:

| Kind | Names and messages |
| --- | --- |
| `Validation` | `NameInvalid` "Enter a name of up to 100 characters." · `RuleRequired` "Set an age or gender rule." · `AgeRangeInvalid` "The ages are not a valid range." · `DuplicateSponsor` "Each sponsor gets one line." · `AmountInvalid` "Enter amounts above zero and no more than $99,999.99." · `PlacesNotConsecutive` "Places must run 1, 2, 3 with no gaps." · `PlacesMustEqualMoney` "The places must add up to the fund's money, which must be above zero." · `PlaceInvalid` "A winner's place starts at 1." · `DuplicateWinner` "A bowler appears twice." · `NotInTournament` "That bowler has no result in this tournament." · `NotEligible` "That bowler does not meet this fund's rules, or their record lacks a birth date or gender." · `SponsorNotFound` "That sponsor does not exist." |
| `Conflict` | `SinglesOnly` "Only singles tournaments can have side prize funds." · `NotOpen` "The tournament must be completed and have its results." · `DuplicateName` "This tournament already has a fund with that name." · `Busy` "Someone else is saving this tournament's funds. Try again." |
| `NotFound` | `NotFound` "The side prize fund was not found." |

### Database

`src/Neba.Api/Database/Configurations`, four files, following `TournamentPrizeListConfiguration` and `TournamentSidePrizeConfiguration`. `AppDbContext` gains `DbSet<SidePrizeFund> SidePrizeFunds`.

```csharp
internal sealed class SidePrizeFundConfiguration : IEntityTypeConfiguration<SidePrizeFund>
{
    internal const string ForeignKeyName = "side_prize_fund_id";

    public void Configure(EntityTypeBuilder<SidePrizeFund> builder)
    {
        builder.ToTable("side_prize_funds", AppDbContext.FinancialSchema, table =>
        {
            table.HasCheckConstraint("ck_side_prize_funds_has_rule",
                "minimum_age IS NOT NULL OR maximum_age IS NOT NULL OR gender IS NOT NULL");
            table.HasCheckConstraint("ck_side_prize_funds_neba_money", "neba_money >= 0");
            table.HasCheckConstraint("ck_side_prize_funds_ages",
                "minimum_age > 0 AND maximum_age > 0 AND minimum_age <= maximum_age");
        });

        builder.ConfigureShadowId();
        builder.Property(f => f.Id).IsUlid();
        builder.HasAlternateKey(f => f.Id);
        builder.Property(f => f.TournamentId).IsUlid("tournament_id").IsRequired();
        builder.Property(f => f.Name).HasMaxLength(SidePrizeFund.MaximumNameLength).IsRequired();
        builder.Property(f => f.MinimumAge);
        builder.Property(f => f.MaximumAge);
        builder.Property(f => f.Gender).HasMaxLength(1);
        builder.Property(f => f.NebaMoney).HasPrecision(7, 2).IsRequired();
        builder.Ignore(f => f.Total);

        builder.HasOne<Tournament>().WithMany()
            .HasForeignKey(f => f.TournamentId).HasPrincipalKey(t => t.Id)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(f => new { f.TournamentId, f.Name }).IsUnique();

        builder.HasMany(f => f.Contributions).WithOne().HasForeignKey(ForeignKeyName).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(f => f.Contributions).HasField("_contributions").UsePropertyAccessMode(PropertyAccessMode.Field);
        // Places and Winners: the same two lines each.
    }
}
```

A check constraint passes when its expression is null, so `ck_side_prize_funds_ages` allows a missing age.

| Table | Columns, in order | Keys, constraints, indexes |
| --- | --- | --- |
| `side_prize_fund_contributions` | id, side_prize_fund_id, sponsor_id, amount (7,2) | `amount > 0`; unique (fund, sponsor); sponsor FK `NoAction`, indexed |
| `side_prize_fund_places` | id, side_prize_fund_id, place, amount (7,2) | `place >= 1`; `amount > 0`; unique (fund, place) |
| `side_prize_fund_winners` | id, side_prize_fund_id, bowler_id, place, amount (7,2), is_scholarship | `place >= 1`; `amount > 0`; unique (fund, bowler); bowler FK `NoAction`, indexed |

- IDs: `IsUlid()` plus `HasAlternateKey`. Bowler and sponsor columns use `BowlerConfiguration.ForeignKeyName` and `SponsorConfiguration.ForeignKeyName`.
- Migration: `AddSidePrizeFunds`, columns reordered by hand to the order above. Follow `.claude/skills/add-ef-migration`.
- `Auditing/AuditingConfiguration.cs`: add the four types beside `TournamentPrizeList`.

### Permission

```csharp
/// <summary>Permission to set up side prize funds and record their winners. Held by Admin, Webmaster, Manager and
/// Tournament Director.</summary>
public static readonly Permissions ManageSideFunds = new("Tournaments.ManageSideFunds", "Manage Side Prize Funds");
```

Add `Permissions.ManageSideFunds` beside `Permissions.ManagePrizeList` in all three role lists in `SecurityRoleSeeder`.

### Contracts (`src/Neba.Api.Contracts/Tournaments/SidePrizeFunds`)

```csharp
public interface ISidePrizeFundsApi
{
    [Get("/tournaments/{tournamentId}/side-prize-funds")]
    Task<IApiResponse<SidePrizeFundsResponse>> ListAsync(string tournamentId, CancellationToken cancellationToken = default);

    [Post("/tournaments/{tournamentId}/side-prize-funds")]
    Task<IApiResponse<CreatedSidePrizeFundResponse>> CreateAsync(
        string tournamentId, [Body] CreateSidePrizeFundRequest request, CancellationToken cancellationToken = default);

    [Put("/tournaments/{tournamentId}/side-prize-funds/{fundId}")]
    Task<IApiResponse> EditAsync(
        string tournamentId, string fundId, [Body] EditSidePrizeFundRequest request, CancellationToken cancellationToken = default);

    [Delete("/tournaments/{tournamentId}/side-prize-funds/{fundId}")]
    Task<IApiResponse> DeleteAsync(string tournamentId, string fundId, CancellationToken cancellationToken = default);

    [Put("/tournaments/{tournamentId}/side-prize-funds/{fundId}/winners")]
    Task<IApiResponse> SaveWinnersAsync(
        string tournamentId, string fundId, [Body] SaveSidePrizeFundWinnersRequest request,
        CancellationToken cancellationToken = default);
}
```

Records (all `sealed record`, XML docs with `<example>`; one per file). Members are `required`, **except a nullable property on a `*Response`**, which is written `public int? MinimumAge { get; init; }`: the API leaves nulls out of its JSON, and `ContractNullabilityTests` fails a required one. This covers `MinimumAge`, `MaximumAge`, `Gender`, `SponsorSlug` and `LogoUrl`, here and under "Public reads":

```csharp
SidePrizeFundInput            { string Name; int? MinimumAge; int? MaximumAge; string? Gender /* "M"|"F" */;
                                decimal NebaMoney;
                                IReadOnlyCollection<SidePrizeFundContributionInput> Contributions;
                                IReadOnlyCollection<SidePrizeFundPlaceInput> Places; }
SidePrizeFundContributionInput { string SponsorId; decimal Amount; }
SidePrizeFundPlaceInput        { int Place; decimal Amount; }
SidePrizeFundWinnerInput       { string BowlerId; int Place; decimal Amount; bool IsScholarship; }

CreateSidePrizeFundRequest     { string TournamentId; SidePrizeFundInput Fund; }
EditSidePrizeFundRequest       { string TournamentId; string FundId; SidePrizeFundInput Fund; }
SaveSidePrizeFundWinnersRequest{ string TournamentId; string FundId; IReadOnlyCollection<SidePrizeFundWinnerInput> Winners; }
CreatedSidePrizeFundResponse   { string Id; }

SidePrizeFundsResponse         { bool CanSaveWinners; int TeamSize; DateOnly StartDate; DateOnly EndDate;
                                 IReadOnlyCollection<SidePrizeFundResponse> Funds; }
SidePrizeFundResponse          { string Id; string Name; int? MinimumAge; int? MaximumAge; string? Gender /* "Male"|"Female" */;
                                 decimal NebaMoney; decimal Total;
                                 IReadOnlyCollection<SidePrizeFundContributionResponse> Contributions;
                                 IReadOnlyCollection<SidePrizeFundPlaceResponse> Places;
                                 IReadOnlyCollection<SidePrizeFundWinnerResponse> Winners;
                                 IReadOnlyCollection<SidePrizeFundWinnerResponse> Suggestions;
                                 IReadOnlyCollection<SidePrizeFundBowlerResponse> Eligible;
                                 IReadOnlyCollection<SidePrizeFundBowlerResponse> Undecided; }
SidePrizeFundContributionResponse { string SponsorId; string SponsorName; decimal Amount; }
SidePrizeFundPlaceResponse     { int Place; decimal Amount; }
SidePrizeFundWinnerResponse    { string BowlerId; string Name; int Place; decimal Amount; bool IsScholarship; bool IsEligible; }
SidePrizeFundBowlerResponse    { string BowlerId; string Name; int ResultPlace; bool MayTakeScholarship; bool StartsAsScholarship; }
```

`Undecided` names bowlers whose record cannot say whether they fit. `IsEligible` is false on a saved winner who no longer qualifies (rules or dates changed, or a results sync removed them).

### Use cases

Folders under `T`: `ListSidePrizeFunds`, `CreateSidePrizeFund`, `EditSidePrizeFund`, `DeleteSidePrizeFund`, `SaveSidePrizeFundWinners`, each with Endpoint, Summary, Validator (where there is a body or ID), Query or Command, Handler; the query also has its DTOs. Endpoints follow `SavePrizeListEndpoint`: `TournamentsEndpointGroup`, version 1.0, `Policies(PermissionCatalog.ManageSideFunds.PolicyName)`, `NoStorePreProcessor`, tag `Admin`, `WithName` equal to the use case name.

| Endpoint | Success | Problem codes |
| --- | --- | --- |
| List | 200 | 400, 401, 403, 404 |
| Create | 201 | 400, 401, 403, 404, 409, 422 |
| Edit | 204 | 400, 401, 403, 404, 409, 422 |
| Delete | 204, also when already gone | 400, 401, 403, 404 (tournament), 409 |
| SaveWinners | 204 | 400, 401, 403, 404, 409, 422 |

Shared files in `T` (not in a use-case folder):

- `SidePrizeFundLock.Key(TournamentId id) => $"side-prize-funds:{id}"`
- `SidePrizeFundResultSender`: a copy of `PrizeListResultSender` (404, 409, 422).
- `SidePrizeFundInputValidator : AbstractValidator<SidePrizeFundInput>`: name present and at most 100; `Gender` null, "M" or "F"; lists not null; each sponsor ID a ULID; `NebaMoney` zero or more; other amounts above zero, `PrecisionScale(7, 2, true)`. Business rules stay in the aggregate.
- The `SaveSidePrizeFundWinners` validator: tournament and fund IDs are ULIDs; `Winners` not null; each `BowlerId` a ULID; each `Amount` `GreaterThan(0)`, at most `SidePrizeFund.MaximumAmount`, `PrecisionScale(7, 2, true)`. Without it `0.001` rounds to zero in the database and returns a 500.
- `SidePrizeFundReader`, registered in `ApplicationConfiguration` beside `PrizeListReader`:

```csharp
internal sealed class SidePrizeFundReader(AppDbContext appDbContext)
{
    public async Task<ErrorOr<SidePrizeFundFacts>> ReadFactsAsync(TournamentId id, CancellationToken cancellationToken)
    {
        var header = await appDbContext.Tournaments.AsNoTracking()
            .IgnoreQueryFilters([BowlingCenterConfiguration.QueryFilters.OpenCentersFilter])
            .Where(t => t.Id == id)
            .Select(t => new
            {
                t.TournamentType, t.Status, t.ResultsRecordedAt, t.StartDate, t.EndDate,
                Results = t.Results.Select(r => new { r.BowlerId, r.Place, r.Bowler.Gender, r.Bowler.DateOfBirth }).ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        return header is null
            ? TournamentErrors.TournamentNotFound(id)
            : new SidePrizeFundFacts(header.TournamentType, header.Status, header.ResultsRecordedAt,
                header.StartDate, header.EndDate,
                header.Results.ToDictionary(r => r.BowlerId,
                    r => new SidePrizeFundBowler(r.Gender, r.DateOfBirth, r.Place)));
    }
}
```

Handlers. Every write takes the lock (30 second wait, `Busy` on failure), saves, then evicts with `CancellationToken.None`.

```csharp
// Every write, inside the lock, first: the eviction needs the season.
var seasonId = await appDbContext.Tournaments
    .Where(t => t.Id == command.TournamentId).Select(t => (SeasonId?)t.SeasonId)
    .SingleOrDefaultAsync(ct);
if (seasonId is null) return TournamentErrors.TournamentNotFound(command.TournamentId);

// Every write, last:
var cashChanged = fund.DomainEvents.Count > 0;   // read before the save clears it
await appDbContext.SaveChangesAsync(ct);
await SidePrizeFundCacheEviction.EvictAsync(cache, command.TournamentId, seasonId.Value, cashChanged);

// Create
var facts = await reader.ReadFactsAsync(command.TournamentId, ct);              // 404
// sponsors exist
var ids = command.Fund.Contributions.Select(c => c.SponsorId).ToList();
if (await appDbContext.Sponsors.CountAsync(s => ids.Contains(s.Id), ct) != ids.Distinct().Count())
    return SidePrizeFundErrors.SponsorNotFound;
if (await appDbContext.SidePrizeFunds.AnyAsync(f => f.TournamentId == command.TournamentId && f.Name == command.Fund.Name.Trim(), ct))
    return SidePrizeFundErrors.DuplicateName;
var fund = SidePrizeFund.Create(command.TournamentId, facts.Value.TournamentType, command.Fund);
if (fund.IsError) return fund.Errors;
appDbContext.SidePrizeFunds.Add(fund.Value);                                    // returns fund.Value.Id

// Edit: load the fund with Contributions and Places (404 unless it belongs to the tournament),
// the same sponsor check, name check excluding itself, then fund.Update(command.Fund).

// Delete
var fund = await appDbContext.SidePrizeFunds.Include(f => f.Winners)
    .SingleOrDefaultAsync(f => f.Id == command.FundId && f.TournamentId == command.TournamentId, ct);
if (fund is null) return Result.Deleted;
fund.PrepareRemoval();
var cashChanged = fund.DomainEvents.Count > 0;
appDbContext.SidePrizeFunds.Remove(fund);
await appDbContext.SaveChangesAsync(ct);
// A removed entity leaves the change tracker before DomainEventDispatcherInterceptor looks, so publish here.
domainEventPublisher.PublishAndClear(fund);
// then EvictAsync

// SaveWinners: facts, load the fund with Winners, fund.ReplaceWinners(command.Winners, facts), save.

// List: facts, then funds with all three children and each contribution's sponsor name and winners' bowler names
// (AsNoTracking, AsSplitQuery). For each fund: Eligible and Undecided from fund.IsEligible over facts.Bowlers,
// Suggestions from SidePrizeFundSuggester when CanSaveWinners, else empty.
```

Eviction, in `T/SidePrizeFundCacheEviction.cs`:

```csharp
internal static class SidePrizeFundCacheEviction
{
    public static async Task EvictAsync(IFusionCache cache, TournamentId tournamentId, SeasonId seasonId, bool cashChanged)
    {
        await cache.RemoveByTagAsync($"neba:tournaments:{tournamentId}", token: CancellationToken.None);
        await cache.RemoveByTagAsync($"neba:tournaments:{seasonId}", token: CancellationToken.None);
        await cache.RemoveByTagAsync("neba:sponsors", token: CancellationToken.None);

        if (cashChanged)
        {
            await cache.RemoveByTagAsync(CacheDescriptors.Stats.SeasonTag(seasonId), token: CancellationToken.None);
        }
    }
}
```

### Sponsor page cache fix

Add `await cache.RemoveByTagAsync("neba:sponsors", token: cancellationToken);` after the existing evictions in `AddTournamentSponsor`, `RemoveTournamentSponsor`, `EditTournamentSponsorAmount`, `EditTournament` and `DeleteTournament` handlers. A delete or edit changes the name and dates the sponsor page lists. One handler test each that asserts the sponsor tag is cleared; write them first and watch them fail.

### Public reads

Add to `GetTournament` and `ListTournamentsInSeason` a second query (not another collection in the main projection), mapped onto the DTO and response:

```csharp
// Nullable members of these responses are not `required` (see Contracts above).
// TournamentDetailResponse
public required IReadOnlyCollection<TournamentSidePrizeFundResponse> SidePrizeFunds { get; init; }

TournamentSidePrizeFundResponse { string Name; int? MinimumAge; int? MaximumAge; string? Gender; decimal Total;
    IReadOnlyCollection<TournamentSidePrizeFundSourceResponse> Sources;
    IReadOnlyCollection<SidePrizeFundPlaceResponse> Places;
    IReadOnlyCollection<TournamentSidePrizeFundWinnerResponse> Winners; }
TournamentSidePrizeFundSourceResponse { string Name; string? SponsorSlug; Uri? LogoUrl; decimal Amount; }   // NEBA: no slug or logo
TournamentSidePrizeFundWinnerResponse { string BowlerId; string Name; int Place; decimal Amount; }

// SeasonTournamentResponse
public required IReadOnlyCollection<SeasonTournamentSidePrizeFundResponse> SidePrizeFunds { get; init; }
SeasonTournamentSidePrizeFundResponse { string Name; decimal Total; IReadOnlyCollection<string> SponsorNames; }
```

- `Features/Tournaments/SeasonTournamentDtoMapping.cs` maps the season list's DTO to its response, so the funds are added there too, with a test.
- Funds are ordered by name. A source's `Name` is the sponsor's name, or "NEBA" for `NebaMoney`, which comes last and only when above zero.
- Winners are empty for a cancelled tournament.
- The DTOs hold primitives only (they are cached).
- `docs/go-live/v1.6.0.md` gains "Clear the cache once (Management Portal, System)": these responses are cached for up to 30 days and outlive a deploy without the new fields.
- `GetSponsorDetail`: add `SidePrizeFundsSponsored` (`TournamentId`, `TournamentName`, `StartDate`, `EndDate`, `FundName`; no amount), newest first, from `appDbContext.SidePrizeFunds` where any contribution has the sponsor, joined to `Tournaments`.
- `EditTournament`: after `updateResult`, if the new type has `TeamSize > 1` and `appDbContext.SidePrizeFunds.AnyAsync(f => f.TournamentId == tournament.Id)`, return `SidePrizeFundErrors.SinglesOnly`.

### Money readers

`YearlyEarningsReader`: a `SideFundSources(window)` beside `SidePrizeSources`.

```csharp
private IQueryable<SideFundSource> SideFundSources(TaxYearWindow window)
{
    var start = window.Start;
    var end = window.End;

    var wins = appDbContext.SidePrizeFunds.AsNoTracking()
        .SelectMany(fund => fund.Winners.Select(w => new { fund.TournamentId, fund.Name, w.BowlerId, w.Amount, w.IsScholarship }));

    var tournaments = appDbContext.Tournaments.AsNoTracking()
        .Where(t => (t.Status == TournamentStatus.Completed || t.Status == TournamentStatus.Truncated)
            && t.EndDate >= start && t.EndDate < end);

    return wins.Join(tournaments, w => w.TournamentId, t => t.Id, (w, t) => new SideFundSource
    {
        BowlerId = w.BowlerId, TournamentId = t.Id, TournamentName = t.Name, EndDate = t.EndDate,
        FundName = w.Name, Amount = w.Amount, IsScholarship = w.IsScholarship,
    });
}
```

- `Classify`: fund money gets its own column, `EarningsPart.SideFundMoney`. Result and side prize amounts are `numeric(6,2)` and fund amounts are `numeric(7,2)`; EF refuses a `Concat` whose columns differ in store type, so fund money must not share `TournamentPrizeMoney` (see the comment above `parts`). All four parts set all three money properties, in the same order, with `0m` for the two that are not theirs. The fund part sets `SideFundMoney = source.IsScholarship ? 0m : source.Amount`. After `GroupBy`: `TournamentPrizeMoney = bowlerParts.Sum(p => p.TournamentPrizeMoney) + bowlerParts.Sum(p => p.SideFundMoney)`. Do not narrow winners to `(6,2)`: that would cap a win at $9,999.99. Add an integration test in which one bowler has a result prize, a side prize, a fund prize and a series payout in one year.
- One bowler's earnings: `SideFunds` (`SideFundEarningRow`) on `BowlerYearlyEarnings`, then `SideFundEarnings` on the DTO and response (`TournamentId`, `TournamentName`, `EndDate`, `FundName`, `Amount`, `IsScholarship`).
- The only other readers of these `SidePrizes` lists are `GetBowlerYearlyEarnings` (handler, endpoint, Summary) and `BowlerEarningsSources.razor`; all gain the new list.

`SeasonStatsBuilder.ReadSideCashAsync` returns both:

```csharp
var prizes = await /* existing query */ .ToListAsync(ct);
var funds = await db.SidePrizeFunds.AsNoTracking()
    .Where(f => tournamentIds.Contains(f.TournamentId))
    .SelectMany(f => f.Winners.Select(w => new SideCashRow(w.BowlerId, f.TournamentId, w.Amount)))
    .ToListAsync(ct);
return [.. prizes, .. funds];
```

`GetSeasonStatsQueryHandler`: add the sum of `IsScholarship` fund winners, with the same tournament filter as `scholarshipSideMoney`.

Prize list copies:

```csharp
internal sealed record PrizeListFundRow(
    int Place, BowlerId BowlerId, string Name, string LegalName, string? UsbcId, int? QualifyingTotal,
    decimal Amount, bool IsScholarship);
internal sealed record PrizeListFund(string Name, IReadOnlyList<PrizeListFundRow> Winners);

// PrizeListModel
[property: JsonIgnore] IReadOnlyList<PrizeListFund> Funds
```

- `PrizeListData` gains `Funds` (name and saved winners), read by `PrizeListReader.ReadAsync`; add winners' IDs to `bowlerIds`. Order funds by name, and winners by place, then bowler name (ordinal), then bowler ID, before both printing and hashing; database row order must not change the fingerprint. Test that the same winners read in another order give the same hash.
- `PrizeListModelBuilder.Fingerprint`: hash the model as today, and append the funds' JSON **only when there are fund winners**; for the public copy, set each fund row's `UsbcId` to null first, as it prints none (test both). Otherwise every copy saved before this change would read as out of date.
- `PrizeListContent` gains `Funds` (heading = fund name, lines: place, bowler, USBC ID on the USBC copy, score, amount with the SMART mark). The SMART footnote counts fund lines too.
- `PrizeListDocument`: one `Section` per fund after Side prizes, same columns as `SidePrizes`.

### E2E mock

`tests/e2e/mock-api/mock-api-server.ts`: add the new required fields (`sidePrizeFunds` on tournament detail and season tournaments, `sidePrizeFundsSponsored` on sponsor detail, `sideFundEarnings` on yearly earnings) in the same commit as each contract.

### Tests

| Area | Tests |
| --- | --- |
| `SidePrizeFund` | Age rule: 18th birthday on the start date (out), the day after (in); 50th birthday on the end date (in), the day after (out); 29 February birth; gender; unknown date or gender returns null; each error; event only when cash changes |
| Money and places | Refused when places are under, over, or there is no money; accepted when equal to the cent |
| Suggester | A sole winner of a $100.50 place gets $100.50; tie across the last paid place; fewer eligible than places; undecided bowlers skipped |
| Handlers (integration) | Each use case; duplicate name; missing sponsor; delete twice; delete with winners publishes the event |
| Readers (integration) | Yearly totals leave out SMART; cancelled left out; season winnings include SMART; public reads; sponsor page lists a fund-only sponsor |
| Fingerprint | A tournament without funds hashes as it did before (pin the value); fund winners change it |
| Endpoints | Unit with Verify snapshots; authorization integration tests for all five |
| Migration and configuration | Each check constraint and unique index |
| Seeder and permissions | `SecurityRoleSeederTests`, `PermissionsTests` |

Factories: `SidePrizeFundFactory` (its `Create()` sets `MaximumAge` 17, `NebaMoney` 100 and one place paying 100), one for each child and each new DTO and response.

### Deferred

- Team events.
- The financial report (#318), which is not built.
- Loading past funds.

### Not checked

- How many bowler records lack a birth date.

## Phase 2: UI

`W` = `src/Neba.Website.Server`. The mockups give layout; where this code and a mockup differ, the code wins. Nothing here has been compiled.

### Styles

Each new component gets a scoped `.razor.css` copied from the mockups' rules, dark values included: `portal.html` for `cols`, `who`, `row`, `flag` and the stacked tables; `detail-a.html` for `purse` (its `.amount`, `.pays` are `purse__amount`, `purse__places` here) and the winners table; `listings.html` for the card's fund line (`fundline` there) and the sponsor badges. The theme has no gold text color: define `--gold-ink` (`#7a5a12`, dark `#F7DC93`) in each file that uses it.

### Area and API client

```csharp
// TournamentAreas
/// <summary>The value of <c>Permissions.ManageSideFunds.PolicyName</c>, which an attribute cannot read.</summary>
public const string SidePrizeFundsPolicy = "Permission:Tournaments.ManageSideFunds";

public static readonly TournamentArea SidePrizeFunds = new()
{
    Name = "Side Prize Funds",
    Group = TournamentAreaGroups.Money,
    Path = "side-prize-funds",
    Icon = "savings",
    HiddenForTeams = true,
    Permission = Permissions.ManageSideFunds
};
```

Add it to `TournamentAreaCatalog.Registered` after `Lineage`. In `tests/Neba.Website.Tests/Tournaments/Portal/TournamentAreaCatalogTests.cs`, the Lineage test asserts that Prize List comes right after Lineage. Change it to assert the order Lineage, Side Prize Funds, Prize List, and fix its `DisplayName`.

```csharp
// ApiServicesConfiguration
services.RegisterApiEndpoint<ISidePrizeFundsApi>(resilience: options =>
    // A create that timed out may still be running.
    DisableUnsafeRetries(options));
```

### Shared text (`W/Tournaments/SidePrizeFundText.cs`)

The portal, the public pages and the card all word rules and money the same way.

```csharp
internal static class SidePrizeFundText
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    // "$100" or "$100.50", never "$100.5". Test both.
    public static string Money(decimal amount)
        => amount.ToString(amount == decimal.Truncate(amount) ? "C0" : "C2", Culture);

    /// <summary>"under 18", "50 and over", "13 to 17", or null when age does not matter.</summary>
    public static string? Ages(int? minimum, int? maximum) => (minimum, maximum) switch
    {
        (null, null) => null,
        (null, { } max) => string.Create(Culture, $"under {max + 1}"),
        ({ } min, null) => string.Create(Culture, $"{min} and over"),
        ({ } min, { } max) => string.Create(Culture, $"{min} to {max}")
    };

    /// <summary>"Under 18", "Women, 50 and over".</summary>
    public static string WhoCanWin(int? minimum, int? maximum, string? gender)
    {
        var who = gender switch { "Female" => "Women", "Male" => "Men", _ => null };
        var text = string.Join(", ", new[] { who, Ages(minimum, maximum) }.OfType<string>());

        return text.Length == 0 ? "Anyone" : char.ToUpper(text[0], Culture) + text[1..];
    }

    /// <summary>"For bowlers under 18 on October 17." Maximum age counts on the first day, minimum on the last.</summary>
    public static string Sentence(int? minimum, int? maximum, string? gender, DateOnly start, DateOnly end)
    {
        var who = gender switch { "Female" => "women", "Male" => "men", _ => "bowlers" };
        string Day(DateOnly date) => date.ToString("MMMM d", Culture);

        return (minimum, maximum) switch
        {
            (null, null) => $"For {who}.",
            (null, { }) => $"For {who} {Ages(null, maximum)} on {Day(start)}.",
            ({ }, null) => $"For {who} {Ages(minimum, null)} on {Day(end)}.",
            _ => $"For {who} at least {minimum} on {Day(end)} and no older than {maximum} on {Day(start)}."
        };
    }
}
```

### Portal (`W/Tournaments/Portal/SidePrizeFunds`)

All three pages start as `SideCuts.razor` does (`@attribute [Authorize(Policy = TournamentAreas.SidePrizeFundsPolicy)]`, `@rendermode @(new InteractiveServerRenderMode(prerender: false))`, `<PageTitle>{Page} - BowlNEBA</PageTitle>`, `ManagementPageHeader` with `HelpDocName="side-prize-funds"`, `DelayedSkeleton`, load error with **Try again**). Each loads in `OnParametersSetAsync` when `Id` or `FundId` changes, and drops an answer for a tournament it has left. All read `ISidePrizeFundsApi.ListAsync`; there is no single-fund GET, and a `FundId` not in the list shows "That fund is no longer here." with a link back.

`SidePrizeFundsPage` (`@page "/tournaments/{Id}/portal/side-prize-funds"`)

```razor
<ManagementPageHeader Title="Side Prize Funds" HelpDocName="side-prize-funds">
    <Actions>
        @if (_funds is { TeamSize: 1 }) { <a class="neba-btn neba-btn-primary" href="@(_base + "/new")">Add fund</a> }
    </Actions>
</ManagementPageHeader>

@* inside the loaded content *@
@if (_funds.TeamSize > 1)
{
    <p>Team tournaments have no side prize funds.</p>
}
else if (_funds.Funds.Count == 0)
{
    <p><strong>No side prize funds yet.</strong></p>
    <p>Add one for money that only some bowlers can win, such as youth bowlers. It shows on the tournament's page as soon as you save it.</p>
}
else
{
    <table class="funds">
        <thead><tr><th>Fund</th><th>Who can win</th><th>Total</th><th>Winners</th></tr></thead>
        <tbody>
            @foreach (var fund in _funds.Funds)
            {
                <tr @key="fund.Id">
                    <td><a href="@(_base + "/" + fund.Id)">@fund.Name</a></td>
                    <td>@SidePrizeFundText.WhoCanWin(fund.MinimumAge, fund.MaximumAge, fund.Gender)</td>
                    <td>@SidePrizeFundText.Money(fund.Total)</td>
                    <td><a href="@(_base + "/" + fund.Id + "/winners")">@WinnersLink(fund)</a></td>
                </tr>
            }
        </tbody>
    </table>
}
```

Neither this table nor the winners table uses `neba-data-table`, which would hide Winners, Amount and SMART on a phone. The list's four columns wrap and fit; the winners table stacks its rows below 768px in its `.razor.css`, as `portal.html` does. This departs from the CLAUDE.md phone-table rule on purpose.

`_base` is `/tournaments/{Id}/portal/side-prize-funds`. `WinnersLink`: `fund.Winners.Count == 0 ? "Choose winners" : fund.Winners.Count.ToString(CultureInfo.CurrentCulture) + " saved"`.

`FundForm.cs` (public, because public components take it as a `[Parameter]`; `Collection<>` as in `PrizeListForm`, since CA1002 forbids a public `List<>`)

```csharp
public sealed class FundForm
{
    public string Name { get; set; } = string.Empty;
    public int? MinimumAge { get; set; }
    public int? MaximumAge { get; set; }
    public string Gender { get; set; } = string.Empty;   // "", "F" or "M"
    public decimal? NebaMoney { get; set; }
    public Collection<SponsorLine> Sponsors { get; } = [];
    public Collection<PlaceLine> Places { get; } = [new()];

    public decimal Money => (NebaMoney ?? 0m) + Sponsors.Sum(s => s.Amount ?? 0m);
    public decimal PlacesTotal => Places.Sum(p => p.Amount ?? 0m);

    /// <summary>The first thing stopping a save, or null. The API checks all of it again.</summary>
    public string? Problem()
    {
        if (string.IsNullOrWhiteSpace(Name)) { return "Enter a name."; }
        if (MinimumAge is null && MaximumAge is null && Gender.Length == 0) { return "Set an age or gender rule."; }
        if (MinimumAge <= 0 || MaximumAge <= 0 || MinimumAge > MaximumAge) { return "The ages are not a valid range."; }
        if (Sponsors.Any(s => s.SponsorId is null)) { return "Pick a sponsor on each line, or remove it."; }
        if (Sponsors.Any(s => s.Amount is not > 0) || NebaMoney < 0) { return "Enter an amount for each money line."; }
        if (Places.Any(p => p.Amount is not > 0)) { return "Enter what each place pays."; }

        return Money > 0 && PlacesTotal == Money
            ? null
            : "The places must add up to the money before you can save.";
    }

    public SidePrizeFundInput ToInput() => new()
    {
        Name = Name.Trim(),
        MinimumAge = MinimumAge,
        MaximumAge = MaximumAge,
        Gender = Gender.Length == 0 ? null : Gender,
        NebaMoney = NebaMoney ?? 0m,
        Contributions = [.. Sponsors.Select(s => new SidePrizeFundContributionInput { SponsorId = s.SponsorId!, Amount = s.Amount!.Value })],
        Places = [.. Places.Select((p, index) => new SidePrizeFundPlaceInput { Place = index + 1, Amount = p.Amount!.Value })]
    };

    // Starts with ArgumentNullException.ThrowIfNull(fund), then copies every field; "Female" -> "F".
    public static FundForm From(SidePrizeFundResponse fund);

    public sealed class SponsorLine
    {
        public Guid Key { get; } = Guid.NewGuid();
        public string? SponsorId { get; set; }
        public string? SavedName { get; init; }     // for a sponsor no longer active
        public decimal? Amount { get; set; }
    }

    public sealed class PlaceLine
    {
        public Guid Key { get; } = Guid.NewGuid();
        public decimal? Amount { get; set; }
    }
}
```

`FundEligibilityPreview.cs`

```csharp
internal sealed record FundPreviewRow(string Who, bool CanWin);

internal static class FundEligibilityPreview
{
    public static IReadOnlyList<FundPreviewRow> For(int? minimum, int? maximum, string gender)
    {
        // Every age at which someone starts or stops fitting.
        int[] limits = [.. new[] { minimum, maximum + 1 }.OfType<int>().Where(a => a > 0).Distinct().Order()];
        int?[] from = [null, .. limits];
        int?[] to = [.. limits.Select(limit => (int?)(limit - 1)), null];
        (string Label, string Value)[] genders = gender.Length == 0
            ? [("Anyone", "")]
            : [("Women", "F"), ("Men", "M")];

        return
        [
            .. genders.SelectMany(g => from.Select((low, band) =>
            {
                var high = to[band];
                var fits = g.Value == gender
                    && (minimum is null || low >= minimum)
                    && (maximum is null || high <= maximum);

                return new FundPreviewRow($"{g.Label}, {SidePrizeFundText.Ages(low, high) ?? "any age"}", fits);
            }))
        ];
    }
}
```

A null `low` or `high` compares false, which is right: an open band does not fit a bound on that side.

Components:

```razor
@* FundWhoCanWin.razor *@
<aside class="who">
    <h2>Who can win</h2>
    <ul aria-live="polite">
        @foreach (var row in FundEligibilityPreview.For(Form.MinimumAge, Form.MaximumAge, Form.Gender))
        {
            <li><span>@row.Who</span>@if (row.CanWin) { <strong>Can win</strong> } else { <span class="no">Cannot win</span> }</li>
        }
    </ul>
</aside>
@code { [Parameter, EditorRequired] public FundForm Form { get; set; } = default!; }
```

```razor
@* FundMoneyLines.razor *@
@foreach (var (line, index) in Form.Sponsors.Select((line, index) => (line, index)))
{
    <div class="row" @key="line.Key">
        <label for="@("sponsor-" + index)">Sponsor</label>
        <NebaAutocomplete TValue="string" TItem="SponsorChoice" Id="@("sponsor-" + index)"
                          Items="@ChoicesFor(line)" DisplayText="@(c => c.Name)" ItemValue="@(c => c.Id)"
                          EmptyLabel="Choose a sponsor" Value="@line.SponsorId"
                          ValueChanged="@(id => Change(() => line.SponsorId = id))" />
        <label>Amount <input type="number" min="0.01" step="0.01" value="@line.Amount"
                             @onchange="@(e => Change(() => line.Amount = ParseMoney(e.Value)))" /></label>
        <button type="button" class="link" @onclick="@(() => Change(() => Form.Sponsors.Remove(line)))">Remove</button>
    </div>
}
<button type="button" class="neba-btn neba-btn-secondary" @onclick="@(() => Change(() => Form.Sponsors.Add(new())))">Add sponsor</button>

<div class="row">
    <strong>NEBA</strong>
    <label>Amount <input type="number" min="0" step="0.01" aria-label="NEBA amount" value="@Form.NebaMoney"
                         @onchange="@(e => Change(() => Form.NebaMoney = ParseMoney(e.Value)))" /></label>
</div>
<p>Total <strong>@SidePrizeFundText.Money(Form.Money)</strong></p>

@code {
    public sealed record SponsorChoice(string Id, string Name);

    [Parameter, EditorRequired] public FundForm Form { get; set; } = default!;
    [Parameter, EditorRequired] public IReadOnlyCollection<SponsorChoice> Sponsors { get; set; } = [];
    [Parameter, EditorRequired] public EventCallback OnChanged { get; set; }

    // Sponsors already on another line are left out. A saved sponsor no longer active stays on its own line.
    private IEnumerable<SponsorChoice> ChoicesFor(FundForm.SponsorLine line)
    {
        var taken = Form.Sponsors.Where(other => other != line).Select(other => other.SponsorId).ToHashSet();
        var choices = Sponsors.Where(c => !taken.Contains(c.Id)).ToList();

        return line.SponsorId is { } id && choices.TrueForAll(c => c.Id != id)
            ? choices.Prepend(new SponsorChoice(id, line.SavedName ?? "Sponsor"))
            : choices;
    }

    private Task Change(Action change)
    {
        change();
        return OnChanged.InvokeAsync();
    }

    private static decimal? ParseMoney(object? value)
        => decimal.TryParse(value?.ToString(), CultureInfo.InvariantCulture, out var typed) ? typed : null;
}
```

The sponsor list comes from `ISponsorsApi.ListActiveSponsorsAsync`, as `TournamentDetail.razor` loads it for tournament sponsors.

`FundPlaces.razor`: same `Form` and `OnChanged` parameters. One row per place, labelled `(index + 1).Ordinalize()`, with a **Pays** number input; **Add place**; **Remove last place** (disabled at one). Below, `role="status"`:

```csharp
private string Balance
{
    get
    {
        var left = Form.Money - Form.PlacesTotal;
        var lead = $"Places total {SidePrizeFundText.Money(Form.PlacesTotal)}. ";

        return left switch
        {
            0 when Form.Money > 0 => lead + "Matches the money.",
            >= 0 => lead + $"{SidePrizeFundText.Money(left)} left to assign before you can save.",
            _ => lead + $"{SidePrizeFundText.Money(-left)} more than the money. Lower a place before you can save."
        };
    }
}
```

`SidePrizeFundEditPage` (`@page ".../side-prize-funds/new"` and `".../side-prize-funds/{FundId}"`)

```razor
<div class="cols">
    <div>
        <fieldset>
            <legend>Fund and rules</legend>
            <FormLabel TValue="string" TargetId="fund-name" Required="true">Name</FormLabel>
            <input id="fund-name" class="neba-input" maxlength="100" @bind="_form.Name" @bind:after="Changed" />
            <label>Youngest <input type="number" min="1" placeholder="Any" @bind="_form.MinimumAge" @bind:after="Changed" /></label>
            <label>Oldest <input type="number" min="1" placeholder="Any" @bind="_form.MaximumAge" @bind:after="Changed" /></label>
            <label>Gender
                <select @bind="_form.Gender" @bind:after="Changed">
                    <option value="">Any</option><option value="F">Women</option><option value="M">Men</option>
                </select>
            </label>
            <p>Oldest age counts on @Day(_funds.StartDate), the first day. Youngest age counts on @Day(_funds.EndDate), the last day.</p>
        </fieldset>
        <fieldset><legend>Money</legend><FundMoneyLines Form="_form" Sponsors="_sponsors" OnChanged="Changed" /></fieldset>
        <fieldset><legend>Places</legend><FundPlaces Form="_form" OnChanged="Changed" /></fieldset>

        @if (_error is not null) { <NebaAlert Severity="NotifySeverity.Error" Title="Not Saved" Message="@_error" Dismissible="false" /> }
        <button type="button" class="neba-btn neba-btn-primary" disabled="@_isBusy" @onclick="SaveAsync">Save fund</button>
        @if (FundId is not null) { <button type="button" class="neba-btn neba-btn-secondary" @onclick="@(() => _isRemoving = true)">Remove fund</button> }
    </div>
    <FundWhoCanWin Form="_form" />
</div>
<DirtyFormGuard IsDirty="@_isDirty" />
```

```csharp
private void Changed() { _isDirty = true; _error = null; }

private async Task SaveAsync()
{
    _error = _form.Problem();
    if (_error is not null) { return; }

    _isBusy = true;
    ErrorOr<Success> result;
    if (FundId is null)
    {
        var request = new CreateSidePrizeFundRequest { TournamentId = Id, Fund = _form.ToInput() };
        // ApiExecutor call to CreateAsync, mapped to Success
    }
    else
    {
        var request = new EditSidePrizeFundRequest { TournamentId = Id, FundId = FundId, Fund = _form.ToInput() };
        // ApiExecutor call to EditAsync
    }
    _isBusy = false;

    if (result.IsError) { _error = result.FirstError.Description; return; }

    _isDirty = false;
    ToastService.Show("Fund Saved", "The fund shows on the tournament's page.", NotifySeverity.Success);
    Navigation.NavigateTo(_base);
}
```

`_isDirty = false` must render before `NavigateTo`, or the guard asks to discard saved work; follow what `PrizeListPage` or another `DirtyFormGuard` page does after a save that leaves the page.

**Remove** uses the site's confirmation modal (as `TournamentDangerZone` does). Body: "Its {n.ToQuantity("saved winner")} {is/are} removed too: {names}. Their fund money leaves their season winnings and earnings." With no winners: "The fund leaves the tournament's page." Confirm calls `DeleteAsync`, clears `_isDirty`, and goes to `_base`.

`SidePrizeFundWinnersPage` (`@page ".../side-prize-funds/{FundId}/winners"`)

- `!_funds.CanSaveWinners`: "Winners can be chosen once the tournament is completed and its results have arrived." Nothing else.
- Rows start from `fund.Winners`, or from `fund.Suggestions` when none are saved (then `_isDirty = true`, with "Suggested from the final standing. Check them and save.").
- Columns (stacked on a phone, where Tournament finish is left out): Place (number), Bowler, Tournament finish (`ResultPlace.Ordinalize()`), Amount, SMART (checkbox shown when `MayTakeScholarship`), **Remove**.
- A row with `IsEligible == false` shows "No longer qualifies. Remove before saving."; save is refused while one remains.
- **Add a winner:** `NebaAutocomplete` over `fund.Eligible` not already listed; the new row takes the next place, no amount, and `StartsAsScholarship`.
- "Cannot tell:" lists `fund.Undecided` by name: "has no birth date or gender on record. Add it to the bowler's record to include them."
- Above the table: "{who can win}. {total} fund. Tournament finish shows where each bowler placed overall."
- Under the table: `role="status"` "Paying {paid} of {total}." When they differ: "{difference} stays unpaid." or "{difference} more than the fund."
- **Save winners** calls `SaveWinnersAsync`, reloads, toasts. `DirtyFormGuard`.

### Public website

View models:

```csharp
public sealed record SidePrizeFundViewModel
{
    public required string Name { get; init; }
    public required string Sentence { get; init; }          // SidePrizeFundText.Sentence
    public required decimal Total { get; init; }
    public required IReadOnlyList<SidePrizeFundSourceViewModel> Sources { get; init; }
    public required IReadOnlyList<decimal> Places { get; init; }
    public required IReadOnlyList<TournamentResultViewModel> Winners { get; init; }
    public bool HasWinners => Winners.Count > 0;
}
public sealed record SidePrizeFundSourceViewModel(string Name, string? SponsorSlug, Uri? LogoUrl, decimal Amount);
```

`TournamentDetailViewModel.SidePrizeFunds` is mapped in `TournamentDetailMappingExtensions`. Winners map to the existing `TournamentResultViewModel` (place, name, amount as `PrizeMoney`, `Points = 0`).

`SidePrizeFundSources.razor` (used by both views): for each source, logo and link to `/sponsors/{slug}` when it has one, else the bold name; then the amount.

`SidePrizeFundNotice.razor` (no winners yet; `detail-a.html`):

```razor
<section class="purse" aria-labelledby="@_headingId">
    <div class="purse__top">
        <h2 id="@_headingId">@Fund.Name</h2>
        <span class="purse__amount">@SidePrizeFundText.Money(Fund.Total)</span>
    </div>
    <p>@Fund.Sentence</p>
    <ul class="purse__places">
        @for (var i = 0; i < Fund.Places.Count; i++)
        {
            <li>@((i + 1).Ordinalize()) <strong>@SidePrizeFundText.Money(Fund.Places[i])</strong></li>
        }
    </ul>
    <SidePrizeFundSources Sources="Fund.Sources" />
</section>
```

In `TournamentDetail.razor`, at the top of `td-body__main`, one notice for each fund without winners, unless the tournament is cancelled.

`SidePrizeFundResults.razor` (a switch view): heading "{Name}, {total}", sentence, sources, then a `results-table` with Place, Bowler, Prize. It does not reuse `ResultsTable`, which has a Points column; move the shared table styles so both use them. It groups winners by `Place` itself, one row listing the names with the **combined** amount, as `ResultsTable` does for ties (bUnit test with two bowlers paid $275 each showing $550).

`LanesAndScores`: the two-way `bool? _showScores` becomes a named view.

```csharp
private const string FirstView = "first";
private const string ScoresView = "scores";
private string? _view;

/// <summary>The funds with winners, each its own view.</summary>
[Parameter] public IReadOnlyList<SidePrizeFundViewModel> Funds { get; set; } = [];

private bool HasFirst => IsScheduled || HasResults;
private bool HasSwitch => HasFirst && (HasScores || Funds.Count > 0);

private string View => _view ?? (SquadId is not null ? ScoresView : FirstView);

private bool ShowingScores => View == ScoresView;
private bool ShowingFirst => View == FirstView;
private static string FundView(int index) => "fund-" + index.ToString(CultureInfo.InvariantCulture);

// Replaces HasScores && !ShowingScores logic: the list is built once someone looks, then stays.
private bool RendersScores => !HasSwitch || ShowingScores || _scoresOpened;

private string Pressed(string view) => View == view ? "true" : "false";

// The only way the view changes. It remembers that scores were open, so "Show all" survives a visit to a fund.
private void Show(string view)
{
    _scoresOpened |= ShowingScores;
    _view = view;
}

private void ShowFirst() => Show(FirstView);

private void ShowScores() => Show(ScoresView);

private void SelectSquad(string squadId)
{
    Show(ScoresView);
    Navigation.NavigateTo(Navigation.GetUriWithQueryParameter("squad", squadId), replace: true);
}
```

```razor
<div class="scores-switch" role="group" aria-label="Show">
    <button type="button" aria-pressed="@Pressed(FirstView)" @onclick="ShowFirst">@(IsScheduled ? "Lane assignments" : "Results")</button>
    @for (var i = 0; i < Funds.Count; i++)
    {
        var view = FundView(i);
        <button type="button" aria-pressed="@Pressed(view)" @onclick="@(() => Show(view))">@Funds[i].Name</button>
    }
    @if (HasScores) { <button type="button" aria-pressed="@Pressed(ScoresView)" @onclick="ShowScores">Squad scores</button> }
</div>
@for (var i = 0; i < Funds.Count; i++)
{
    <div hidden="@(View != FundView(i))"><SidePrizeFundResults Fund="Funds[i]" /></div>
}
```

- Both first-view blocks (lane assignments and results) use `hidden="@((HasSwitch || _loading) && !ShowingFirst)"`. Do not write it as `HasScores or _loading`: with funds and no squad scores, results would stay on screen under the fund view. Add a bUnit test for funds without scores.
- A `?squad=` link with no scores must still show the first view: once the load ends without scores, treat `ScoresView` as `FirstView`.
- `Funds` takes only funds with winners.
- With three or more buttons on a phone, the switch wraps (drop the two-button `nowrap` rule when `Funds.Count > 0`).

Cards: `SeasonTournamentViewModel.SidePrizeFunds` (`Name`, `Total`, `SponsorNames`), mapped in `Tournaments/TournamentApiService.MapToViewModel` (with a test). The upcoming list reuses the season query, so it needs nothing else. In `TournamentUpcomingCard` and `TournamentHero`, not on a cancelled event:

```razor
@foreach (var fund in Tournament.SidePrizeFunds)
{
    <p class="tournament-upcoming-card__fund">
        <strong>@fund.Name @SidePrizeFundText.Money(fund.Total)</strong>@if (fund.SponsorNames.Count > 0) { <span>, sponsored by @fund.SponsorNames.Humanize("and")</span> }
    </p>
}
```

`SponsorDetail`: merge the two lists in the mapping, so one tournament shows once.

```csharp
public sealed record SponsorDetailTournamentViewModel
{
    // existing members, plus:
    public IReadOnlyList<string> FundNames { get; init; } = [];
}
```

`SponsorMappingExtensions.ToViewModel`: group `TournamentsSponsored` and `SidePrizeFundsSponsored` by `TournamentId`, take name and dates from either, order by `StartDate` descending. In the list, after the **Title Sponsor** badge, one badge for each fund name. `HasTournamentsSponsored` needs no change.

### Staff earnings (`BowlerEarningsSources.razor`)

Add `SideFundEarnings.Count == 0` to the empty test, and after **Side prizes**:

```razor
@if (Sources.Earnings.SideFundEarnings.Count > 0)
{
    <h2 class="src-head">Side prize funds</h2>
    <ul class="src-list">
        @foreach (var win in Sources.Earnings.SideFundEarnings)
        {
            <li @key="(win.TournamentId, win.FundName)">
                <span>@win.TournamentName<span class="mgmt-muted mgmt-small">@(" ended " + TaxEarningsDisplay.Date(win.EndDate) + ", " + win.FundName + (win.IsScholarship ? ", scholarship, not counted" : string.Empty))</span></span>
                <b class="src-amount">@TaxEarningsDisplay.Money(win.Amount)</b>
            </li>
        }
    </ul>
}
```

### Tests

- **bUnit, portal:** list (funds, empty, team, load error); fund form (each `Problem()` message, places under and over, save, API error, dirty guard, inactive sponsor kept, sponsor not offered twice, remove with and without winners); winners (not open, saved, suggested, ineligible row blocks save, add, SMART shown only when allowed, paid line).
- **Unit:** `SidePrizeFundText` each branch; `FundEligibilityPreview` for youth, senior, range and gender.
- **bUnit, public:** notice only without winners and not when cancelled; switch with funds and no scores, and with both; `?squad=` with no scores; card and hero lines with and without sponsors; sponsor page merge; earnings rows.
- **Playwright:** `PortalSideFunds.spec.ts` (add, refused while unbalanced, save, edit, remove, winners, leave with unsaved changes) with `useMockLock`; additions to `TournamentDetail.spec.ts`, `Tournaments.spec.ts`, `Sponsors.spec.ts`; mock routes for the five calls.
- Factories for the new view models and `FundForm` where tests need them.

### Docs

- New `docs/help/side-prize-funds.md`, with screenshots; updates to the prize list and 1099 earnings help.
- `docs/policies/README.md` row for `Permission:Tournaments.ManageSideFunds`.
- `docs/ubiquitous-language.md`: Side Prize Fund; note under Added Money that fund money is not part of it.
- `docs/go-live/v1.6.0.md`: the migration, and that the role seeder grants the new permission.

### Mockups

In `docs/plans/mockups/tournament-side-prize-funds/`. They link the site's theme file. The dashed box in a corner switches views and dark mode and is not part of the design.

| File | Shows |
| --- | --- |
| `portal.html` | Fund list, empty state, fund form with **Who can win**, remove confirmation, winners, before results |
| `detail-a.html` | Tournament page, before and after. Option A, chosen 2026-12-31: a panel with a gold top rule, places always shown |
| `listings.html` | Fund lines on an upcoming tournament card; fund entries in the sponsor page list |

On a phone the winners table stacks each winner into a block.

## Commit plan

Order matters: the permission comes before the endpoints that need it, and every place that counts side prize money comes before the endpoint that can record fund winners. Every commit builds, passes its own tests and ends with the session's attribution lines. A contract change carries its `mock-api-server.ts` change.

- [x] **1. Add the side prize fund plan**
  Files: this plan, `docs/plans/mockups/tournament-side-prize-funds/`.
  Why: the design the later commits are built from.
- [x] **2. Clear the sponsor page cache when sponsorships change**
  Files: the five tournament handlers under "Sponsor page cache fix" and their tests (written first, seen to fail).
  Why: the sponsor page can show an old list for 30 days.
- [x] **3. Add the Manage Side Prize Funds permission**
  Files: `Permission.cs`, `SecurityRoleSeeder.cs`, `docs/policies/README.md`, `SecurityRoleSeederTests`, `PermissionsTests`.
  Why: the endpoints need it to exist and be granted.
- [x] **4. Add the side prize fund domain**
  Files: the IDs, inputs, aggregate, children, suggester and errors in `Features/Tournaments/Domain`; factories; unit tests (age rule, places equal money, winners, ties).
  Why: every rule in one place, tested without a database.
- [ ] **5. Add the side prize fund tables**
  Files: four configurations, `AppDbContext`, `AuditingConfiguration`, migration `AddSidePrizeFunds`, constraint tests, `docs/go-live/v1.6.0.md`.
  Why: schema on its own, so the migration is reviewed by itself.
- [ ] **6. Count side fund money in earnings and season stats**
  Files: `YearlyEarningsReader`, `BowlerYearlyEarnings` and its DTO, response, handler, endpoint and Summary, `SeasonStatsBuilder`, `GetSeasonStatsQueryHandler`, `BowlerEarningsSources.razor`, mock, tests.
  Why: the money counts before anyone can record it.
- [ ] **7. Print side fund winners on the prize list**
  Files: `PrizeListReader`, `PrizeListModelBuilder`, `PrizeListContent`, `PrizeListDocument`, tests (including the unchanged fingerprint).
  Why: both copies must show every prize.
- [ ] **8. Add the endpoints that set up side prize funds**
  Files: contracts and `ISidePrizeFundsApi`; `ListSidePrizeFunds`, `CreateSidePrizeFund`, `EditSidePrizeFund`, `DeleteSidePrizeFund`; reader, lock, validator, result sender, eviction; `ApplicationConfiguration`; `EditTournament` team refusal; tests.
  Why: the list response already carries winners and suggestions, so the next commit only adds the save.
- [ ] **9. Add the endpoint that saves side fund winners**
  Files: `SaveSidePrizeFundWinners` and tests.
  Why: the one write that moves money into earnings.
- [ ] **10. Add the Side Prize Funds list and fund form to the Tournament Portal**
  Files: the area and catalog, `TournamentAreaCatalogTests`, `ApiServicesConfiguration`, `SidePrizeFundText`, list and fund pages, `FundForm`, preview, the three components, mock routes, bUnit tests, first half of `PortalSideFunds.spec.ts`.
  Why: staff can set a fund up.
- [ ] **11. Add the side fund winners page**
  Files: `SidePrizeFundWinnersPage`, bUnit tests, rest of the spec.
  Why: staff can record who won.
- [ ] **12. Return side prize funds on public tournament and sponsor reads**
  Files: `GetTournament`, `ListTournamentsInSeason`, `SeasonTournamentDtoMapping`, `GetSponsorDetail`, `docs/go-live/v1.6.0.md`, their contracts and Summaries, mock fields, tests.
  Why: the data the public pages need.
- [ ] **13. Show side prize funds on the tournament page**
  Files: view models and mapping, `SidePrizeFundSources`, `SidePrizeFundNotice`, `SidePrizeFundResults`, `LanesAndScores`, `TournamentDetail.razor`, bUnit and `TournamentDetail.spec.ts` tests.
  Why: advertises each fund and shows its winners.
- [ ] **14. Show side prize funds on tournament cards and sponsor pages**
  Files: `TournamentUpcomingCard`, `TournamentHero`, `SeasonTournamentViewModel`, `TournamentApiService`, `SponsorDetail.razor`, its view model and mapping, bUnit and e2e tests.
  Why: people see a fund before they open the tournament.
- [ ] **15. Document side prize funds**
  Files: `docs/help/side-prize-funds.md` with screenshots, prize list and earnings help, `docs/ubiquitous-language.md`.
  Why: help and glossary, written against the finished screens.
- [ ] **16. Run dotnet format**
  Run `dotnet format` at the repo root and commit what it changes, by name. If nothing changes, tick this without a commit.
