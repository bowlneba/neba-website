using Bogus;

using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.TestFactory.Tournaments;

public static class CompetitorGamesFactory
{
    public const int ValidScore = 200;

    public static readonly IReadOnlyList<int> ValidScores = [ValidScore, ValidScore, ValidScore, ValidScore, ValidScore];

    /// <summary>A competitor with a finished five-game squad by default.</summary>
    /// <param name="competitorId">A new id when null.</param>
    /// <param name="scores">The scores for games 1, 2 and so on.</param>
    internal static CompetitorGames Create(Ulid? competitorId = null, IReadOnlyList<int>? scores = null)
        => new(
            competitorId ?? Ulid.NewUlid(),
            [.. (scores ?? ValidScores).Select((score, index) => new GameScore(index + 1, score))]);

    internal static IReadOnlyCollection<CompetitorGames> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<CompetitorGames> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            competitorId: Ulid.Parse(Ulid.BogusString(faker), System.Globalization.CultureInfo.InvariantCulture),
            scores: [.. Enumerable.Range(0, 5).Select(_ => faker.Random.Int(100, 300))]))];
    }
}
