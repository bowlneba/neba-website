using Bogus;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.GetSquadScores;

namespace Neba.TestFactory.Tournaments;

public static class GetSquadScoresDtoFactory
{
    /// <summary>One squad's standings by default.</summary>
    /// <param name="standings">One squad's standings when null.</param>
    /// <param name="hasStandings">False for a tournament that shows no squad scores.</param>
    internal static GetSquadScoresDto Create(
        SquadStandingsDto? standings = null,
        bool hasStandings = true)
        => new()
        {
            Standings = hasStandings ? standings ?? SquadStandingsDtoFactory.Create() : null
        };

    internal static IReadOnlyCollection<GetSquadScoresDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<GetSquadScoresDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. SquadStandingsDtoFactory.Bogus(count, faker).Select(standings => Create(standings))];
    }
}
