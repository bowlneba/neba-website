using ErrorOr;

namespace Neba.Api.Features.BowlingCenters.Domain;

internal static class LaneConfigurationErrors
{
    public static Error RangesRequired
        => Error.Validation("LaneConfiguration.Ranges.Required", "Lane configuration must contain at least one lane range.");

    public static Error RangesOverlapping(LaneRange first, LaneRange second)
        => Error.Validation(
            "LaneConfiguration.Ranges.Overlapping",
            $"Ranges {first.StartLane}-{first.EndLane} and {second.StartLane}-{second.EndLane} overlap.");

    public static Error RangesAdjacent(LaneRange first, LaneRange second)
        => Error.Validation(
            "LaneConfiguration.Ranges.Adjacent",
            $"Ranges {first.StartLane}-{first.EndLane} and {second.StartLane}-{second.EndLane} touch and have the same pin fall type. Enter them as one range.");
}