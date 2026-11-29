using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

public static class MatchPlayFinishFactory
{
    public const int ValidRound = 8;
    public const int ValidScore = 200;

    public static MatchPlayFinish Create(int? round = null, int? score = ValidScore)
        => new(round ?? ValidRound, score);

    public static IReadOnlyList<MatchPlayFinish> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count)
            .Select(_ => Create(faker.PickRandom(2, 4, 8, 16, 32), faker.Random.Int(100, 300)))];
    }
}
