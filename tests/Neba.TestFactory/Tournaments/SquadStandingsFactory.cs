using Bogus;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.SquadCuts;

namespace Neba.TestFactory.Tournaments;

public static class SquadStandingsFactory
{
    public const int ValidGamesPerSquad = 5;

    internal static SquadStandings Create(
        SquadId? squadId = null,
        IReadOnlyList<Standing>? finished = null,
        IReadOnlyList<Standing>? didNotFinish = null)
    {
        finished ??= [StandingFactory.Create()];
        didNotFinish ??= [];

        return new(
            squadId ?? SquadId.New(),
            finished.Count + didNotFinish.Count,
            ValidGamesPerSquad,
            Spots: null,
            Advancing: null,
            CutScore: null,
            finished,
            didNotFinish);
    }

    internal static IReadOnlyCollection<SquadStandings> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return Bogus(count, faker);
    }

    internal static IReadOnlyCollection<SquadStandings> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            squadId: new SquadId(Ulid.BogusString(faker)),
            finished: [.. StandingFactory.Bogus(3, faker)]))];
    }
}