using Neba.Api.Contracts.Memberships.GetFirstSeasonCounts;

namespace Neba.TestFactory.Memberships;

public static class FirstSeasonCountsResponseFactory
{
    public const int ValidNewMembers = 84;
    public const int ValidBowledTwoOrMore = 51;

    public static FirstSeasonCountsResponse Create(int? newMembers = null, int? bowledTwoOrMore = null)
        => new()
        {
            NewMembers = newMembers ?? ValidNewMembers,
            BowledTwoOrMore = bowledTwoOrMore ?? ValidBowledTwoOrMore
        };

    // Correlation: those who bowled 2 or more are some of the new members.
    internal static IReadOnlyCollection<FirstSeasonCountsResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ =>
        {
            var newMembers = faker.Random.Int(0, 200);
            return Create(newMembers: newMembers, bowledTwoOrMore: faker.Random.Int(0, newMembers));
        })];
    }

    public static IReadOnlyCollection<FirstSeasonCountsResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
