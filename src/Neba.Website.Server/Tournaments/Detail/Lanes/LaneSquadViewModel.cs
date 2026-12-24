using System.Globalization;

namespace Neba.Website.Server.Tournaments.Detail.Lanes;

/// <summary>One squad's lanes.</summary>
public sealed record LaneSquadViewModel
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>The squad's ID.</summary>
    public required string Id { get; init; }

    /// <summary>When the squad starts, in Eastern time.</summary>
    public required DateTimeOffset StartsAt { get; init; }

    /// <summary>The bowlers in lane then letter order.</summary>
    public required IReadOnlyList<LaneRowViewModel> Rows { get; init; }

    /// <summary>"Saturday, January 9, 1:00 PM".</summary>
    public string Heading => StartsAt.ToString("dddd, MMMM d, h:mm tt", Culture);
}
