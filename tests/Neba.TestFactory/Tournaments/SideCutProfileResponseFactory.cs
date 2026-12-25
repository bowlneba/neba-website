using Neba.Api.Contracts.SideCuts.ListSideCuts;

namespace Neba.TestFactory.Tournaments;

public static class SideCutProfileResponseFactory
{
    public static SideCutProfileResponse Create(
        string? gender = null,
        int? minimumAge = null,
        int? maximumAge = null,
        IReadOnlyCollection<string>? sideCutIds = null)
        => new()
        {
            Gender = gender,
            MinimumAge = minimumAge,
            MaximumAge = maximumAge,
            SideCutIds = sideCutIds ?? [SideCutResponseFactory.ValidId]
        };

    public static IReadOnlyCollection<SideCutProfileResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue)
        {
            faker.Random = new Randomizer(seed.Value);
        }

        return [.. Enumerable.Range(0, count).Select(_ => new SideCutProfileResponse
        {
            Gender = faker.PickRandom("Female", "Male", null),
            MinimumAge = faker.Random.Int(18, 70),
            MaximumAge = null,
            SideCutIds = [Ulid.BogusString(faker)]
        })];
    }
}
