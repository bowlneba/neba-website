using Bogus;

using Neba.Website.Server.LiveUpdates;
using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.TestFactory.Tournaments;

public static class LaneAssignmentsSnapshotFactory
{
    public const LiveState ValidState = LiveState.Live;

    // With no lanes given, the snapshot is one from before the first read succeeded.
    internal static LaneAssignmentsSnapshot Create(
        LiveState? state = null,
        LaneAssignmentsViewModel? lanes = null,
        DateTimeOffset? lastReadAt = null)
        => new()
        {
            State = state ?? ValidState,
            Lanes = lanes,
            LastReadAt = lastReadAt
        };

    internal static IReadOnlyCollection<LaneAssignmentsSnapshot> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            state: faker.PickRandom<LiveState>(),
            lanes: LaneAssignmentsViewModelFactory.Create(squads: LaneSquadViewModelFactory.Bogus(2, faker)),
            lastReadAt: faker.Date.RecentOffset(refDate: LaneSquadViewModelFactory.ValidStartsAt)))];
    }
}