using System.Globalization;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>Where one bowler starts.</summary>
public sealed record LaneRowViewModel
{
    /// <summary>The odd lane of the pair.</summary>
    public required int PairStart { get; init; }

    /// <summary>The spot letter.</summary>
    public required string SpotLetter { get; init; }

    /// <summary>The bowler's display name.</summary>
    public required string BowlerName { get; init; }

    /// <summary>"5-6".</summary>
    public string Pair => PairLabel(PairStart);

    internal static string PairLabel(int pairStart)
        => string.Create(CultureInfo.InvariantCulture, $"{pairStart}-{pairStart + 1}");

    internal bool Matches(IReadOnlyList<string> words)
    {
        var name = EligibleBowlerViewModel.NormalizeName(BowlerName);

        return words.All(word => name.Contains(word, StringComparison.Ordinal));
    }
}
