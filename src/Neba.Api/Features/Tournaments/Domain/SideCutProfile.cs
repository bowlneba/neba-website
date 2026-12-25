using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A kind of bowler the side cuts tell apart, and the side cuts it fits.</summary>
internal sealed record SideCutProfile(
    Gender? Gender, int? MinimumAge, int? MaximumAge, IReadOnlyList<SideCutId> Fits)
{
    /// <summary>One row per kind, women first. Includes kinds that fit no side cut.</summary>
    public static IReadOnlyList<SideCutProfile> For(IReadOnlyCollection<SideCut> sideCuts)
    {
        var criteria = sideCuts.SelectMany(sideCut => sideCut.AllCriteria()).ToList();

        // Every age at which someone starts or stops fitting.
        int[] limits =
        [
            .. criteria.SelectMany(c => new[] { c.MinimumAge, c.MaximumAge + 1 }).OfType<int>().Distinct().Order()
        ];
        int?[] from = [null, .. limits];
        int?[] to = [.. limits.Select(limit => (int?)(limit - 1)), null];
        Gender?[] genders = criteria.Exists(c => c.GenderRequirement is not null)
            ? [Bowlers.Domain.Gender.Female, Bowlers.Domain.Gender.Male]
            : [null];

        var onDate = new DateOnly(2000, 1, 1); // Any date: only the age matters.
        var profiles = new List<SideCutProfile>();

        for (var band = 0; band < from.Length; band++)
        {
            var born = onDate.AddYears(-(from[band] ?? to[band] ?? 30));
            var rows = genders
                .Select(gender => new SideCutProfile(gender, from[band], to[band],
                [
                    .. sideCuts.Where(s => s.Matches(gender, born, onDate) == true)
                        .OrderBy(s => s.DisplayOrder)
                        .Select(s => s.Id)
                ]))
                .ToList();

            // When gender makes no difference in a band, show one row for everyone.
            if (rows.Count == 2 && rows[0].Fits.SequenceEqual(rows[1].Fits))
            {
                rows = [rows[0] with { Gender = null }];
            }

            profiles.AddRange(rows);
        }

        // Stable sort: ages stay in order within each gender.
        return [.. profiles.OrderBy(profile => profile.Gender == Bowlers.Domain.Gender.Male)];
    }
}
