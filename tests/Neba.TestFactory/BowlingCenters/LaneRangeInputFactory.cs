using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

namespace Neba.TestFactory.BowlingCenters;

public static class LaneRangeInputFactory
{
    public const int ValidStartLane = 1;
    public const int ValidEndLane = 10;
    public const string ValidPinFallType = "FF";

    public static LaneRangeInput Create(int? startLane = null, int? endLane = null, string? pinFallType = null)
        => new()
        {
            StartLane = startLane ?? ValidStartLane,
            EndLane = endLane ?? ValidEndLane,
            PinFallType = pinFallType ?? ValidPinFallType
        };
}
