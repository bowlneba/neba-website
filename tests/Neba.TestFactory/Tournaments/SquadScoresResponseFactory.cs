using Bogus;

using Neba.Api.Contracts.Tournaments.ListSquadScores;

namespace Neba.TestFactory.Tournaments;

public static class SquadScoresResponseFactory
{
    public static SquadScoresResponse Create(
        IReadOnlyCollection<SquadStandingsResponse>? squads = null)
        => new()
        {
            Squads = squads ?? [SquadStandingsResponseFactory.Create()]
        };

    public static IReadOnlyCollection<SquadScoresResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadScoresResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            squads: SquadStandingsResponseFactory.Bogus(2, faker)))];
    }
}