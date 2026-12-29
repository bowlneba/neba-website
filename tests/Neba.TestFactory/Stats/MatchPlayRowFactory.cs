using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Stats;

internal static class MatchPlayRowFactory
{
    public const int ValidScore = 200;
    public const int ValidGames = 1;
    public const int ValidHighGame = 200;
    public const bool ValidWinner = true;

    public static MatchPlayRow Create(
        BowlerId? bowlerId = null,
        TournamentId? tournamentId = null,
        int? score = null,
        int? games = null,
        int? highGame = null,
        bool? winner = null)
        => new(
            bowlerId ?? BowlerId.New(),
            tournamentId ?? TournamentId.New(),
            score ?? ValidScore,
            games ?? ValidGames,
            highGame ?? ValidHighGame,
            winner ?? ValidWinner);

    public static IReadOnlyCollection<MatchPlayRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new MatchPlayRow(
                BowlerId.New(),
                TournamentId.New(),
                faker.Random.Int(150, 300),
                1,
                faker.Random.Int(150, 300),
                faker.Random.Bool()))];
    }
}
