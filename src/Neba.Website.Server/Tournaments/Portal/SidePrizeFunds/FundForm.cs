using System.Collections.ObjectModel;

using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.Website.Server.Tournaments.Portal.SidePrizeFunds;

/// <summary>A side prize fund while staff edit it.</summary>
public sealed class FundForm
{
    /// <summary>The highest age a rule can name; the API holds the same limit.</summary>
    public const int MaximumAllowedAge = 120;

    /// <summary>The fund's name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The youngest age that can win.</summary>
    public int? MinimumAge { get; set; }

    /// <summary>The oldest age that can win.</summary>
    public int? MaximumAge { get; set; }

    /// <summary>"", "F" or "M".</summary>
    public string Gender { get; set; } = string.Empty;

    /// <summary>NEBA's own money.</summary>
    public decimal? NebaMoney { get; set; }

    /// <summary>The sponsors' money.</summary>
    public Collection<SponsorLine> Sponsors { get; } = [];

    /// <summary>What each place pays, first place first.</summary>
    public Collection<PlaceLine> Places { get; } = [new()];

    /// <summary>All the money in the fund.</summary>
    public decimal Money => (NebaMoney ?? 0m) + Sponsors.Sum(s => s.Amount ?? 0m);

    /// <summary>What the places add up to.</summary>
    public decimal PlacesTotal => Places.Sum(p => p.Amount ?? 0m);

    /// <summary>Whether any place has an amount; a fund can be saved without places until they are set.</summary>
    public bool HasPlaces => Places.Any(p => p.Amount is not null);

    /// <summary>The first thing stopping a save, or null. The API checks all of it again.</summary>
    public string? Problem()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            return "Enter a name.";
        }

        if (MinimumAge is null && MaximumAge is null && Gender.Length == 0)
        {
            return "Set an age or gender rule.";
        }

        if (MinimumAge is <= 0 or > MaximumAllowedAge
            || MaximumAge is <= 0 or > MaximumAllowedAge
            || MinimumAge > MaximumAge)
        {
            return "The ages are not a valid range.";
        }

        if (Sponsors.Any(s => s.SponsorId is null))
        {
            return "Pick a sponsor on each line, or remove it.";
        }

        if (Sponsors.Any(s => s.Amount is not > 0) || NebaMoney < 0)
        {
            return "Enter an amount for each money line.";
        }

        if (!HasPlaces)
        {
            return null;
        }

        var isPlaceBlank = Places.Any(p => p.Amount is not > 0);

        return isPlaceBlank ? "Enter what each place pays." : TotalProblem();
    }

    private string? TotalProblem() => Money > 0 && PlacesTotal == Money
        ? null
        : "The places must add up to the money before you can save.";

    /// <summary>What to send. Call only when <see cref="Problem"/> is null.</summary>
    public SidePrizeFundInput ToInput() => new()
    {
        Name = Name.Trim(),
        MinimumAge = MinimumAge,
        MaximumAge = MaximumAge,
        Gender = Gender.Length == 0 ? null : Gender,
        NebaMoney = NebaMoney ?? 0m,
        Contributions =
        [
            .. Sponsors.Select(s => new SidePrizeFundContributionInput { SponsorId = s.SponsorId!, Amount = s.Amount!.Value })
        ],
        Places = HasPlaces ? [.. Places.Select((p, index) => new SidePrizeFundPlaceInput { Place = index + 1, Amount = p.Amount!.Value })] : []
    };

    /// <summary>The form for a saved fund.</summary>
    public static FundForm From(SidePrizeFundResponse fund)
    {
        ArgumentNullException.ThrowIfNull(fund);

        var form = new FundForm
        {
            Name = fund.Name,
            MinimumAge = fund.MinimumAge,
            MaximumAge = fund.MaximumAge,
            Gender = fund.Gender switch { "Female" => "F", "Male" => "M", _ => string.Empty },
            NebaMoney = fund.NebaMoney
        };

        foreach (var contribution in fund.Contributions)
        {
            form.Sponsors.Add(new SponsorLine
            {
                SponsorId = contribution.SponsorId,
                SavedName = contribution.SponsorName,
                Amount = contribution.Amount
            });
        }

        form.Places.Clear();
        foreach (var place in fund.Places.OrderBy(p => p.Place))
        {
            form.Places.Add(new PlaceLine { Amount = place.Amount });
        }

        return form;
    }

    /// <summary>One sponsor's money.</summary>
    public sealed class SponsorLine
    {
        /// <summary>Keeps the row's inputs with it when another is removed.</summary>
        public Guid Key { get; } = Guid.NewGuid();

        /// <summary>The sponsor.</summary>
        public string? SponsorId { get; set; }

        /// <summary>The saved name, for a sponsor no longer active.</summary>
        public string? SavedName { get; init; }

        /// <summary>The money.</summary>
        public decimal? Amount { get; set; }
    }

    /// <summary>One place.</summary>
    public sealed class PlaceLine
    {
        /// <summary>Keeps the row's inputs with it.</summary>
        public Guid Key { get; } = Guid.NewGuid();

        /// <summary>What it pays.</summary>
        public decimal? Amount { get; set; }
    }
}