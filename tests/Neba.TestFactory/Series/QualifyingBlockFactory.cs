using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

public static class QualifyingBlockFactory
{
    public const int ValidScore = 1000;
    public const int ValidHighGame = 220;

    public static QualifyingBlock Create(int? score = null, int? highGame = null)
        => new(score ?? ValidScore, highGame ?? ValidHighGame);

    public static IReadOnlyList<QualifyingBlock> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => Create(faker.Random.Int(700, 1400), faker.Random.Int(150, 300)))];
    }
}
