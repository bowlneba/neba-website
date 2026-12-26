using Neba.Website.Server.Tournaments.Detail;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.Website.Server.Tournaments.Portal.Lanes;

/// <summary>One bowler in a squad, as staff see them.</summary>
public sealed record RegistrationViewModel
{
    /// <summary>The registration's ID.</summary>
    public required string RegistrationId { get; init; }

    /// <summary>The bowler's display name.</summary>
    public required string BowlerName { get; init; }

    /// <summary>False for a reservation.</summary>
    public required bool IsPaid { get; init; }

    /// <summary>The odd lane of the bowler's pair, or null with no lane.</summary>
    public required int? FirstLane { get; init; }

    /// <summary>The spot letter, or null with no lane.</summary>
    public required string? SpotLetter { get; init; }

    /// <summary>Whether a membership was bought with this registration.</summary>
    public required bool BoughtMembership { get; init; }

    /// <summary>Whether the bowler also paid for an earlier squad.</summary>
    public required bool IsReentry { get; init; }

    /// <summary>Whether the bowler is in the NEBA Hall of Fame.</summary>
    public required bool HallOfFame { get; init; }

    /// <summary>The side cut the bowler is in, or null with none.</summary>
    public required string? SideCutName { get; init; }

    /// <summary>The side cut's color.</summary>
    public required string? SideCutColor { get; init; }

    /// <summary>Whether the side cut cannot be worked out, with a birth date or gender missing.</summary>
    public required bool SideCutUnknown { get; init; }

    /// <summary>"11-12 C", or "no lane yet".</summary>
    public string Place => FirstLane is { } lane ? LaneRowViewModel.PairLabel(lane) + " " + SpotLetter : "no lane yet";

    internal bool Matches(IReadOnlyList<string> words)
    {
        var name = EligibleBowlerViewModel.NormalizeName(BowlerName);

        return words.Count > 0 && words.All(word => name.Contains(word, StringComparison.Ordinal));
    }
}