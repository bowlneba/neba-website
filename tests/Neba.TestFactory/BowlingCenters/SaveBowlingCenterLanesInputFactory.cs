using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterLanes;

namespace Neba.TestFactory.BowlingCenters;

public static class SaveBowlingCenterLanesInputFactory
{
    public const uint ValidVersion = 1234;

    public static SaveBowlingCenterLanesInput Create(uint? version = null, IReadOnlyCollection<LaneRangeInput>? ranges = null)
        => new() { Version = version ?? ValidVersion, Ranges = ranges ?? [LaneRangeInputFactory.Create()] };
}
