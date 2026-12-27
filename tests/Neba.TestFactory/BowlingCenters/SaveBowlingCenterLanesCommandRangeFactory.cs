using Neba.Api.Features.BowlingCenters.SaveBowlingCenterLanes;

namespace Neba.TestFactory.BowlingCenters;

internal static class SaveBowlingCenterLanesCommandRangeFactory
{
    public static SaveBowlingCenterLanesCommandRange Create(int? startLane = null, int? endLane = null, string? pinFallType = null)
        => new()
        {
            StartLane = startLane ?? LaneRangeInputFactory.ValidStartLane,
            EndLane = endLane ?? LaneRangeInputFactory.ValidEndLane,
            PinFallType = pinFallType ?? LaneRangeInputFactory.ValidPinFallType
        };
}
