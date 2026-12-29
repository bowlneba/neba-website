using Bogus;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Stats;

internal static class ResultRowFactory
{
    public const int ValidPlace = 1;
    public const decimal ValidPrizeMoney = 500m;
    public const int ValidPoints = 100;

    public static ResultRow Create(
        BowlerId? bowlerId = null,
        TournamentId? tournamentId = null,
        int? place = null,
        decimal? prizeMoney = null,
        int? points = null,
        int? sideCut = null)
        => new(
            bowlerId ?? BowlerId.New(),
            tournamentId ?? TournamentId.New(),
            place ?? ValidPlace,
            prizeMoney ?? ValidPrizeMoney,
            points ?? ValidPoints,
            sideCut);

    public static IReadOnlyCollection<ResultRow> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new ResultRow(
                BowlerId.New(),
                TournamentId.New(),
                faker.Random.Int(1, 40),
                faker.Random.Int(0, 1000),
                faker.Random.Int(0, 100),
                null))];
    }
}
