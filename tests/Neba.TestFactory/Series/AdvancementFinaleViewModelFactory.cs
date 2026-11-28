using Neba.Website.Server.Series;

namespace Neba.TestFactory.Series;

public static class AdvancementFinaleViewModelFactory
{
    public const int ValidFinalistCount = 4;

    /// <summary>Four finalists, not Official, nothing allowed.</summary>
    internal static AdvancementFinaleViewModel Create(
        int? finalistCount = null,
        DateTimeOffset? officialAt = null,
        bool canReplace = false,
        bool canEnterOrder = false,
        bool canMarkOfficial = false)
        => new(finalistCount ?? ValidFinalistCount, officialAt, canReplace, canEnterOrder, canMarkOfficial);

    internal static IReadOnlyList<AdvancementFinaleViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(1, count).Select(index => Create(finalistCount: faker.Random.Int(2, 8)))];
    }
}
