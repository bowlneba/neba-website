using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.ListSideCuts;

namespace Neba.TestFactory.Tournaments;

internal static class SideCutsDtoFactory
{
    public static SideCutsDto Create(
        IReadOnlyCollection<SideCutDto>? sideCuts = null,
        IReadOnlyList<SideCutProfile>? profiles = null)
        => new()
        {
            SideCuts = sideCuts ?? [SideCutDtoFactory.Create()],
            Profiles = profiles ?? [new SideCutProfile(null, 50, null, [new SideCutId("01000000000000000000000001")])]
        };

    public static IReadOnlyCollection<SideCutsDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new SideCutsDto
        {
            SideCuts = SideCutDtoFactory.Bogus(3, faker.Random.Int()),
            Profiles = [new SideCutProfile(null, faker.Random.Int(18, 70), null, [new SideCutId(Ulid.BogusString(faker))])]
        })];
    }
}
