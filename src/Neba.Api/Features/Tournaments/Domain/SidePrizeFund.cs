using ErrorOr;

using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>Extra money for a tournament that only some of its bowlers can win.</summary>
public sealed class SidePrizeFund : AggregateRoot
{
    /// <summary>The longest a name can be.</summary>
    public const int MaximumNameLength = 100;
    /// <summary>The most one line, place or prize can hold.</summary>
    public const decimal MaximumAmount = 99_999.99m;
    /// <summary>The highest age a rule can name, which keeps the birthday arithmetic within real dates.</summary>
    public const int MaximumAllowedAge = 120;

    private readonly List<SidePrizeFundContribution> _contributions = [];
    private readonly List<SidePrizeFundPlace> _places = [];
    private readonly List<SidePrizeFundWinner> _winners = [];

    private SidePrizeFund() { }

    /// <summary>The fund's ID.</summary>
    public SidePrizeFundId Id { get; private init; }
    /// <summary>The tournament the fund belongs to.</summary>
    public TournamentId TournamentId { get; private init; }
    /// <summary>The fund's name, unique within its tournament.</summary>
    public string Name { get; private set; } = string.Empty;
    /// <summary>The youngest a winner may be on the end date; null for no minimum.</summary>
    public int? MinimumAge { get; private set; }
    /// <summary>The oldest a winner may be on the start date; null for no maximum.</summary>
    public int? MaximumAge { get; private set; }
    /// <summary>The only gender that can win; null for any.</summary>
    public Gender? Gender { get; private set; }
    /// <summary>What NEBA puts in.</summary>
    public decimal NebaMoney { get; private set; }

    /// <summary>The sponsors' money.</summary>
    public IReadOnlyCollection<SidePrizeFundContribution> Contributions => _contributions;
    /// <summary>What each place pays.</summary>
    public IReadOnlyCollection<SidePrizeFundPlace> Places => _places;
    /// <summary>The saved winners.</summary>
    public IReadOnlyCollection<SidePrizeFundWinner> Winners => _winners;

    /// <summary>All the fund's money.</summary>
    public decimal Total => NebaMoney + _contributions.Sum(c => c.Amount);

    /// <summary>A new fund for a singles tournament.</summary>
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

    /// <summary>Replaces the name, rules, money and places. A fund with no places need not balance yet. Winners stay.</summary>
    public ErrorOr<Success> Update(SidePrizeFundDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var checkedRows = Check(definition);
        if (checkedRows.IsError)
        {
            return checkedRows.Errors;
        }

        var (contributions, places) = checkedRows.Value;

        Name = definition.Name.Trim();
        MinimumAge = definition.MinimumAge;
        MaximumAge = definition.MaximumAge;
        Gender = definition.Gender;
        NebaMoney = definition.NebaMoney;

        // Rows that stay keep their id, so no unique key is deleted and inserted in one save.
        _contributions.RemoveAll(old => !definition.Contributions.Any(d => d.SponsorId == old.SponsorId));
        foreach (var line in contributions)
        {
            if (_contributions.Find(c => c.SponsorId == line.SponsorId) is { } existing)
            {
                existing.Set(line.Amount);
            }
            else
            {
                _contributions.Add(line);
            }
        }

        _places.RemoveAll(old => !definition.Places.Any(d => d.Place == old.Place));
        foreach (var row in places)
        {
            if (_places.Find(p => p.Place == row.Place) is { } existing)
            {
                existing.Set(row.Amount);
            }
            else
            {
                _places.Add(row);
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
        var genderFits = GenderFits(gender);
        var ageFits = AgeFits(dateOfBirth, startDate, endDate);

        // One false settles it; otherwise one unknown leaves it unknown.
        return (genderFits, ageFits) switch
        {
            (false, _) or (_, false) => false,
            (true, true) => true,
            _ => null
        };
    }

    private bool? GenderFits(Gender? gender) => (Gender, gender) switch
    {
        (null, _) => true,
        (_, null) => null,
        _ => gender == Gender
    };

    private bool? AgeFits(DateOnly? dateOfBirth, DateOnly startDate, DateOnly endDate)
        => (MinimumAge, MaximumAge, dateOfBirth) switch
        {
            (null, null, _) => true,
            (_, _, null) => null,
            (var min, var max, { } born) => (min is null || born.AddYears(min.Value) <= endDate)
                && (max is null || born.AddYears(max.Value + 1) > startDate)
        };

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

        var winners = new List<SidePrizeFundWinner>(definitions.Count);
        foreach (var d in definitions)
        {
            var checkedWinner = CheckWinner(d, facts);
            if (checkedWinner.IsError)
            {
                return checkedWinner.Errors;
            }

            winners.Add(checkedWinner.Value);
        }

        var before = Cash();

        _winners.RemoveAll(old => !definitions.Any(d => d.BowlerId == old.BowlerId));
        foreach (var winner in winners)
        {
            if (_winners.Find(w => w.BowlerId == winner.BowlerId) is { } existing)
            {
                existing.Set(winner);
            }
            else
            {
                _winners.Add(winner);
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

    private ErrorOr<SidePrizeFundWinner> CheckWinner(SidePrizeFundWinnerDefinition d, SidePrizeFundFacts facts)
    {
        if (!facts.Bowlers.TryGetValue(d.BowlerId, out var bowler))
        {
            return SidePrizeFundErrors.NotInTournament;
        }

        if (IsEligible(bowler.Gender, bowler.DateOfBirth, facts.StartDate, facts.EndDate) != true)
        {
            return SidePrizeFundErrors.NotEligible;
        }

        var winner = SidePrizeFundWinner.Create(d);
        return !winner.IsError && d.IsScholarship
            && !TournamentResult.AllowsScholarship(bowler.DateOfBirth, facts.EndDate.Year)
            ? TournamentResultErrors.ScholarshipNotAllowed
            : winner;
    }

    private static ErrorOr<(List<SidePrizeFundContribution> Contributions, List<SidePrizeFundPlace> Places)> Check(
        SidePrizeFundDefinition d)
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

        if (d.MinimumAge is <= 0 or > MaximumAllowedAge
            || d.MaximumAge is <= 0 or > MaximumAllowedAge
            || d.MinimumAge > d.MaximumAge)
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

        var contributions = d.Contributions.Select(SidePrizeFundContribution.Create).ToList();
        var places = d.Places.Select(SidePrizeFundPlace.Create).ToList();
        var rowErrors = contributions.SelectMany(c => c.ErrorsOrEmptyList)
            .Concat(places.SelectMany(p => p.ErrorsOrEmptyList))
            .ToList();
        if (rowErrors.Count > 0)
        {
            return rowErrors[0];
        }

        // Money can be set before the places are: only a fund with places has to balance.
        if (d.Places.Count == 0)
        {
            return (contributions.ConvertAll(c => c.Value), new List<SidePrizeFundPlace>());
        }

        if (!d.Places.Select(p => p.Place).Order().SequenceEqual(Enumerable.Range(1, d.Places.Count)))
        {
            return SidePrizeFundErrors.PlacesNotConsecutive;
        }

        var money = d.NebaMoney + d.Contributions.Sum(c => c.Amount);

        return money <= 0 || d.Places.Sum(p => p.Amount) != money
            ? SidePrizeFundErrors.PlacesMustEqualMoney
            : (contributions.ConvertAll(c => c.Value), places.ConvertAll(p => p.Value));
    }

    private List<(string Bowler, decimal Amount, bool Scholarship)> Cash()
        => [.. _winners.Select(w => (w.BowlerId.ToString(), w.Amount, w.IsScholarship)).Order()];
}