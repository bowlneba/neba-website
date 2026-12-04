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

    internal static IReadOnlyCollection<BowlingCenterRecordLaneRangeDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);
        return [.. LaneRangeFactory.Bogus(count, faker)
            .Select(range => Create(range.StartLane, range.EndLane, range.PinFallType))];
    }

    public static IReadOnlyCollection<BowlingCenterRecordLaneRangeDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}