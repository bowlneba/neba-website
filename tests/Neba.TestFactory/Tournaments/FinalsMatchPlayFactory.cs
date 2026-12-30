using Bogus;

using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.TestFactory.Bowlers;

namespace Neba.TestFactory.Tournaments;

public static class FinalsMatchPlayFactory
{
    public const int ValidScore = 200;

    internal static FinalsMatchCompetitor Competitor(
        int bowler, bool won = false, bool forfeited = false, IReadOnlyList<int>? games = null, int? rollOff = null)
        => new(FinalsCutFieldFactory.Id(bowler), won, forfeited, games ?? (forfeited ? [] : [ValidScore]), rollOff);

    internal static FinalsMatchPlayFinalist Finalist(int bowler, int? seed = null, bool seeded = true)
        => new(
            FinalsCutFieldFactory.Id(bowler),
            NameFactory.Create(firstName: "Al", lastName: "Bowler" + bowler),
            seeded ? seed ?? bowler : null);

    /// <summary>A final between seeds 1 and 2 by default.</summary>
    internal static FinalsMatchPlay Create(
        IReadOnlyList<FinalsMatchPlayFinalist>? finalists = null, IReadOnlyList<FinalsMatch>? matches = null)
        => FinalsMatchPlay.Create(
            finalists ?? [Finalist(1), Finalist(2)],
            matches ?? [new FinalsMatch(2, 1, 1, [Competitor(1, won: true, games: [220]), Competitor(2)])]);

    internal static FinalsMatchPlay Bogus(int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Create(matches:
        [
            new FinalsMatch(2, 1, 1,
            [
                Competitor(1, won: true, games: [faker.Random.Int(201, 300)]),
                Competitor(2, games: [faker.Random.Int(100, 200)]),
            ])
        ]);
    }
}
