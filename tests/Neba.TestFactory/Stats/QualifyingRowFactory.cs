using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Stats;

internal static class QualifyingRowFactory
{
    public const int ValidScore = 1000;
    public const int ValidGames = 5;
    public const int ValidHighGame = 230;

    public static QualifyingRow Create(
        BowlerId? bowlerId = null,
        TournamentId? tournamentId = null,
        int? score = null,
        int? games = null,
        int? highGame = null)
        => new(
            bowlerId ?? BowlerId.New(),
            tournamentId ?? TournamentId.New(),
            score ?? ValidScore,
            games ?? ValidGames,
            highGame ?? ValidHighGame);

    public static IReadOnlyCollection<QualifyingRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new QualifyingRow(
                BowlerId.New(),
                TournamentId.New(),
                faker.Random.Int(800, 1200),
                5,
                faker.Random.Int(200, 300)))];
    }
}
