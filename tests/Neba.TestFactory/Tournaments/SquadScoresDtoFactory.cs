using Bogus;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.ListSquadScores;

namespace Neba.TestFactory.Tournaments;

public static class SquadScoresDtoFactory
{
    internal static SquadScoresDto Create(
        IReadOnlyCollection<SquadStandingsDto>? squads = null)
        => new()
        {
            Squads = squads ?? [SquadStandingsDtoFactory.Create()]
        };

    internal static IReadOnlyCollection<SquadScoresDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadScoresDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            squads: SquadStandingsDtoFactory.Bogus(2, faker)))];
    }
}