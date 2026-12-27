using ErrorOr;

namespace Neba.Api.Features.BowlingCenters.Domain;

/// <summary>
/// Represents the overall configuration of lanes in a bowling center, consisting of one or more LaneRange instances. This class provides methods to calculate the total number of lane pairs and to validate that the lane ranges do not overlap or have adjacent ranges with the same pin fall type, which would indicate they should be merged. The equality implementation ensures that two LaneConfiguration instances are considered equal if their lane ranges are identical in sequence and content.
/// </summary>
public sealed record LaneConfiguration
{
    /// <summary>
    /// A read-only collection of LaneRange instances that define the contiguous blocks of usable lanes in the bowling center. Each LaneRange must be valid and the collection must not contain overlapping or adjacent ranges with the same pin fall type. This property is required to ensure that the lane configuration is properly defined and can be used for scoring and certification purposes.
    /// </summary>
    public required IReadOnlyCollection<LaneRange> Ranges { get; init; }

    /// <summary>
    /// Calculates the total number of lane pairs across all lane ranges in this configuration. This is done by summing the PairCount of each LaneRange in the Ranges collection. The total pair count is essential for determining the capacity of the bowling center and for scoring purposes, as it indicates how many pairs of lanes are available for play.
    /// </summary>
    public int TotalPairCount
        => Ranges.Sum(r => r.PairCount);

    /// <summary>
    /// Creates a LaneConfiguration instance with validation. Ensures that the provided collection of LaneRange instances is not null or empty, that the ranges do not overlap, and that adjacent ranges with the same pin fall type are not allowed (they should be merged instead). Returns an ErrorOr&lt;LaneConfiguration&gt; containing either a valid LaneConfiguration or validation errors if any of the conditions are not met.
    /// </summary>
    public static ErrorOr<LaneConfiguration> Create(IReadOnlyCollection<LaneRange> ranges)
    {
        if (ranges is null || ranges.Count == 0)
        {
            return LaneConfigurationErrors.RangesRequired;
        }

        var sorted = ranges.OrderBy(range => range.StartLane).ThenBy(range => range.EndLane).ToList();
        List<Error> errors = [];
        var furthest = sorted[0];

        foreach (var next in sorted.Skip(1))
        {
            if (furthest.EndLane >= next.StartLane)
            {
                errors.Add(LaneConfigurationErrors.RangesOverlapping(furthest, next));
            }
            else if (furthest.EndLane + 1 == next.StartLane && furthest.PinFallType == next.PinFallType)
            {
                errors.Add(LaneConfigurationErrors.RangesAdjacent(furthest, next));
            }

            if (next.EndLane > furthest.EndLane)
            {
                furthest = next;
            }
        }

        if (errors.Count > 0)
        {
            return errors;
        }

        // A List, not a read-only wrapper: EF removes the replaced rows from this collection after a save.
        return new LaneConfiguration { Ranges = sorted };
    }

    /// <inheritdoc/>
    public bool Equals(LaneConfiguration? other)
        => other is not null && Ranges.SequenceEqual(other.Ranges);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = new HashCode();

        foreach (var range in Ranges)
        {
            hash.Add(range);
        }

        return hash.ToHashCode();
    }
}