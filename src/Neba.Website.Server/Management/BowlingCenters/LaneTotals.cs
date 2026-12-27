using Humanizer;

using Neba.Api.Contracts.BowlingCenters;

namespace Neba.Website.Server.Management.BowlingCenters;

/// <summary>Lanes and pairs in a set of ranges. A lane in two ranges counts once.</summary>
internal readonly record struct LaneTotals(int Lanes)
{
    public int Pairs => Lanes / 2;

    /// <summary>"60 lanes, 30 pairs", for the view and the toast.</summary>
    public string Listed => $"{"lane".ToQuantity(Lanes)}, {"pair".ToQuantity(Pairs)}";

    /// <summary>"60 lanes (30 pairs)", for the old and new totals.</summary>
    public string Compact => $"{"lane".ToQuantity(Lanes)} ({"pair".ToQuantity(Pairs)})";

    /// <summary>A range with a blank, reversed or out-of-range number is left out.</summary>
    public static LaneTotals From(IEnumerable<(int? Start, int? End)> ranges)
        => new(ranges
            .Where(range => range.Start >= 1 && range.End <= LaneLimits.MaxLaneNumber && range.End > range.Start)
            .SelectMany(range => Enumerable.Range(range.Start!.Value, range.End!.Value - range.Start.Value + 1))
            .Distinct()
            .Count());
}