using Humanizer;

using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>Two lanes bowled as a pair, and who is on them.</summary>
public sealed record LanePairViewModel
{
    /// <summary>The odd lane.</summary>
    public required int FirstLane { get; init; }

    /// <summary>The most bowlers the pair holds, or null when that is not known.</summary>
    public required int? MaxBowlers { get; init; }

    /// <summary>The bowlers by spot.</summary>
    public required IReadOnlyList<RegistrationViewModel> Bowlers { get; init; }

    /// <summary>"5-6".</summary>
    public string Label => LaneRowViewModel.PairLabel(FirstLane);

    /// <summary>Whether more bowlers are on the pair than it holds.</summary>
    public bool IsOver => Bowlers.Count > MaxBowlers;

    private string OverNote => IsOver ? ", over the limit" : string.Empty;

    /// <summary>"3 of 5", "6 of 5, over the limit", or "3 bowlers" when the most is not known.</summary>
    public string CountText => MaxBowlers is { } most
        ? Bowlers.Count.ToString(DisplayCulture.English) + " of " + most.ToString(DisplayCulture.English)
            + OverNote
        : "bowler".ToQuantity(Bowlers.Count, formatProvider: DisplayCulture.English);
}
