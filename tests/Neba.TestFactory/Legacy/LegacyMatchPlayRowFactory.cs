using Bogus;

using Neba.Api.Legacy.Tournaments;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Legacy;

public static class LegacyMatchPlayRowFactory
{
    public const int ValidId = 1;
    public const int ValidRound = 2;
    public const int ValidScore = 200;
    public const int ValidGames = 1;

    internal static LegacyMatchPlayRow Create(
        int? id = null,
        int? bowlerId = null,
        int? round = null,
        int? score = null,
        int? games = null,
        int? highGame = null,
        bool? winner = null)
        => new(
            id ?? ValidId,
            bowlerId ?? BowlerFactory.ValidSoftwareLegacyId,
            round ?? ValidRound,
            score ?? ValidScore,
            games ?? ValidGames,
            highGame ?? score ?? ValidScore,
            winner ?? true);

    internal static IReadOnlyCollection<LegacyMatchPlayRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            id: i + 1,
            bowlerId: i + 1,
            score: faker.Random.Int(100, 300),
            winner: i % 2 == 0))];
    }
}
