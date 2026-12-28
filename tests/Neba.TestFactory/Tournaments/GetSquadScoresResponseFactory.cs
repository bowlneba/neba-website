using Bogus;

using Neba.Api.Contracts.Tournaments.GetSquadScores;
using Neba.Api.Contracts.Tournaments.ListSquadScores;

namespace Neba.TestFactory.Tournaments;

public static class GetSquadScoresResponseFactory
{
    /// <summary>One squad's standings by default.</summary>
    /// <param name="standings">One squad's standings when null.</param>
    /// <param name="hasStandings">False for a tournament that shows no squad scores.</param>
    public static GetSquadScoresResponse Create(
        SquadStandingsResponse? standings = null,
        bool hasStandings = true)
        => new()
        {
            Standings = hasStandings ? standings ?? SquadStandingsResponseFactory.Create() : null
        };

    public static IReadOnlyCollection<GetSquadScoresResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<GetSquadScoresResponse> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. SquadStandingsResponseFactory.Bogus(count, faker).Select(standings => Create(standings))];
    }
}
