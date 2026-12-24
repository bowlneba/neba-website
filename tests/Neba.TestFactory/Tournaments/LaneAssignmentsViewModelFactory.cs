using Bogus;

using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.TestFactory.Tournaments;

public static class LaneAssignmentsViewModelFactory
{
    public static LaneAssignmentsViewModel Create(bool? hasEnded = null, IReadOnlyList<LaneSquadViewModel>? squads = null)
        => new()
        {
            HasEnded = hasEnded ?? false,
            Squads = squads ?? [LaneSquadViewModelFactory.Create()]
        };

    public static IReadOnlyCollection<LaneAssignmentsViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(squads: LaneSquadViewModelFactory.Bogus(2, faker)))];
    }
}
