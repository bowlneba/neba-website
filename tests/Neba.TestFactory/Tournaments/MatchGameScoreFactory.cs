using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class MatchGameScoreFactory
{
    public const short ValidGameNumber = 1;
    public const int ValidScore = 200;

    public static MatchGameScore Create(
        short? gameNumber = null,
        BowlerId? bowlerId = null,
        int? score = null,
        bool baker = false)
    {
        var result = MatchGameScore.Create(
            gameNumber ?? ValidGameNumber,
            baker ? null : bowlerId ?? BowlerId.New(),
            score ?? ValidScore);

        return result.IsError
            ? throw new InvalidOperationException($"Failed to create match game score: {result.Errors[0].Description}")
            : result.Value;
    }

    public static IReadOnlyCollection<MatchGameScore> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            (short)(i + 1), new BowlerId(Ulid.BogusString(faker)), faker.Random.Int(0, 300)))];
    }
}
