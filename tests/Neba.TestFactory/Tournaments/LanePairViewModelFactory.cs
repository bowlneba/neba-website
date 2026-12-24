using Bogus;

using Neba.Website.Server.Tournaments.Portal.Lanes;

namespace Neba.TestFactory.Tournaments;

public static class LanePairViewModelFactory
{
    public const int ValidFirstLane = 11;
    public const int ValidMaxBowlers = 5;

    public static LanePairViewModel Create(
        int? firstLane = null,
        int? maxBowlers = null,
        IReadOnlyList<RegistrationViewModel>? bowlers = null,
        bool hasMax = true)
        => new()
        {
            FirstLane = firstLane ?? ValidFirstLane,
            MaxBowlers = hasMax ? maxBowlers ?? ValidMaxBowlers : null,
            Bowlers = bowlers ?? [RegistrationViewModelFactory.Create(firstLane: firstLane ?? ValidFirstLane)]
        };

    /// <summary>Pairs in a row.</summary>
    public static IReadOnlyList<LanePairViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        var first = faker.Random.Int(0, 10);

        // Each pair's bowler gets an ID of their own.
        return [.. Enumerable.Range(0, count).Select(i => Create(
            firstLane: ((first + i) * 2) + 1,
            bowlers:
            [
                RegistrationViewModelFactory.Create(
                    registrationId: faker.Random.String2(26, "0123456789ABCDEFGHJKMNPQRSTVWXYZ"),
                    firstLane: ((first + i) * 2) + 1)
            ]))];
    }
}