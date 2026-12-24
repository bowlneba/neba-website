using Bogus;

using Neba.Website.Server.Tournaments.Detail.Lanes;

namespace Neba.TestFactory.Tournaments;

public static class LaneRowViewModelFactory
{
    public const int ValidPairStart = 11;
    public const string ValidSpotLetter = "A";
    public const string ValidBowlerName = "Dave Smith";

    private const string SpotLetters = "ABCDEFGH";

    public static LaneRowViewModel Create(int? pairStart = null, string? spotLetter = null, string? bowlerName = null)
        => new()
        {
            PairStart = pairStart ?? ValidPairStart,
            SpotLetter = spotLetter ?? ValidSpotLetter,
            BowlerName = bowlerName ?? ValidBowlerName
        };

    public static IReadOnlyList<LaneRowViewModel> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyList<LaneRowViewModel> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        var firstPair = faker.Random.Int(0, 10);

        return [.. Enumerable.Range(0, count).Select(i => Create(
            pairStart: ((firstPair + (i / SpotLetters.Length)) * 2) + 1,
            spotLetter: SpotLetters[i % SpotLetters.Length].ToString(),
            bowlerName: faker.Name.FullName()))];
    }
}
