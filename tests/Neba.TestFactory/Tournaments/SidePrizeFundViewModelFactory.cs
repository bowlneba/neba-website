using Neba.Website.Server.Tournaments.Detail;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundViewModelFactory
{
    public const string ValidName = "Youth Prize Fund";
    public const string ValidSentence = "For bowlers under 18 on October 17.";
    public const decimal ValidTotal = 1300m;

    public static SidePrizeFundViewModel Create(
        string? name = null,
        string? sentence = null,
        decimal? total = null,
        IReadOnlyList<SidePrizeFundSourceViewModel>? sources = null,
        IReadOnlyList<decimal>? places = null,
        IReadOnlyList<TournamentResultViewModel>? winners = null)
        => new()
        {
            Name = name ?? ValidName,
            Sentence = sentence ?? ValidSentence,
            Total = total ?? ValidTotal,
            Sources = sources ??
            [
                new SidePrizeFundSourceViewModel("Sample Pro Shop", "sample-pro-shop", null, 1000m),
                new SidePrizeFundSourceViewModel("NEBA", null, null, 300m)
            ],
            Places = places ?? [550m, 350m, 200m],
            Winners = winners ?? []
        };
}
