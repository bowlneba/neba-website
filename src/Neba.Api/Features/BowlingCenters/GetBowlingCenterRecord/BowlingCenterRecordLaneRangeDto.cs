namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed record BowlingCenterRecordLaneRangeDto
{
    public required int StartLane { get; init; }

    public required int EndLane { get; init; }

    public required string PinFallType { get; init; }
}
