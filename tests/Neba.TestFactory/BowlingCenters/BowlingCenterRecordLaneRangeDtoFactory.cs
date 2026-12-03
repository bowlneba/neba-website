using Neba.Api.Features.BowlingCenters.Domain;
using Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

namespace Neba.TestFactory.BowlingCenters;

internal static class BowlingCenterRecordLaneRangeDtoFactory
{
    public static BowlingCenterRecordLaneRangeDto Create(int? startLane = null, int? endLane = null, PinFallType? pinFallType = null)
        => new()
        {
            StartLane = startLane ?? LaneRangeFactory.ValidStartLane,
            EndLane = endLane ?? LaneRangeFactory.ValidEndLane,
            PinFallType = (pinFallType ?? LaneRangeFactory.ValidPinFallType).Name
        };
}
