using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

internal static class SideCutProfileFactory
{
    public const int ValidMinimumAge = 50;

    public static SideCutProfile Create(
        Gender? gender = null,
        int? minimumAge = null,
        int? maximumAge = null,
        IReadOnlyList<SideCutId>? fits = null)
        => new(gender, minimumAge ?? ValidMinimumAge, maximumAge, fits ?? [new SideCutId(SideCutDtoFactory.ValidId)]);

    public static IReadOnlyList<SideCutProfile> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            minimumAge: faker.Random.Int(18, 70),
            fits: [new SideCutId(Ulid.BogusString(faker))]))];
    }
}