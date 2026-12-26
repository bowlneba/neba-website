using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSideCuts;

namespace Neba.TestFactory.Tournaments;

internal static class SideCutProfileDtoFactory
{
    public const int ValidMinimumAge = 50;

    public static SideCutProfileDto Create(
        string? gender = null,
        int? minimumAge = null,
        int? maximumAge = null,
        IReadOnlyCollection<SideCutId>? sideCutIds = null)
        => new()
        {
            Gender = gender,
            MinimumAge = minimumAge ?? ValidMinimumAge,
            MaximumAge = maximumAge,
            SideCutIds = sideCutIds ?? [new SideCutId(SideCutDtoFactory.ValidId)]
        };

    public static IReadOnlyCollection<SideCutProfileDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            minimumAge: faker.Random.Int(18, 70),
            sideCutIds: [new SideCutId(Ulid.BogusString(faker))]))];
    }
}