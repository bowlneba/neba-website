using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class TournamentSideCutFactory
{
    public const int ValidPriority = 1;
    public const int ValidRatio = 7;

    public static TournamentSideCut Create(
        SideCutId? sideCutId = null,
        int? priority = null,
        int? ratio = null,
        SideCut? sideCut = null)
    {
        var result = TournamentSideCut.Create(
            sideCutId ?? sideCut?.Id ?? SideCutId.New(),
            priority ?? ValidPriority,
            ratio ?? ValidRatio,
            sideCut);

        return result.IsError
            ? throw new InvalidOperationException(result.FirstError.Description)
            : result.Value;
    }

    public static IReadOnlyCollection<TournamentSideCut> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            sideCutId: new SideCutId(Ulid.BogusString(faker)),
            priority: faker.Random.Int(1, 3),
            ratio: faker.Random.Int(4, 10)))];
    }
}
