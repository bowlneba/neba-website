using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Features.BowlingCenters.Domain;

namespace Neba.TestFactory.BowlingCenters;

public static class BowlingCenterRecordLaneRangeResponseFactory
{
    public static BowlingCenterRecordLaneRangeResponse Create(int? startLane = null, int? endLane = null, PinFallType? pinFallType = null)
        => new()
        {
            StartLane = startLane ?? LaneRangeFactory.ValidStartLane,
            EndLane = endLane ?? LaneRangeFactory.ValidEndLane,
            PinFallType = (pinFallType ?? LaneRangeFactory.ValidPinFallType).Name
        };
}
