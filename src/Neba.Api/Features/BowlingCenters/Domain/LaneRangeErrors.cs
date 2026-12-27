using ErrorOr;

namespace Neba.Api.Features.BowlingCenters.Domain;

internal static class LaneRangeErrors
{
    public static Error PinFallTypeRequired(int startLane, int endLane)
        => Error.Validation("LaneRange.PinFallType.Required", $"Range {startLane}-{endLane} needs a pin fall type.");

    public static Error StartLaneMustBeOdd(int startLane, int endLane)
        => Error.Validation("LaneRange.StartLane.MustBeOdd", $"Range {startLane}-{endLane} must start on an odd lane.");

    public static Error EndLaneMustBeEven(int startLane, int endLane)
        => Error.Validation("LaneRange.EndLane.MustBeEven", $"Range {startLane}-{endLane} must end on an even lane.");

    public static Error EndLaneMustExceedStartLane(int startLane, int endLane)
        => Error.Validation("LaneRange.EndLane.MustExceedStartLane", $"Range {startLane}-{endLane} must end on a higher lane than it starts.");
}