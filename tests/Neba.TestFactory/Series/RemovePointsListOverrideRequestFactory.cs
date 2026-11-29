using Neba.Api.Features.Series.RemovePointsListOverride;

namespace Neba.TestFactory.Series;

internal static class RemovePointsListOverrideRequestFactory
{
    public static RemovePointsListOverrideRequest Create(
        string? id = null,
        string? overrideId = null,
        int? version = null,
        bool? omitVersion = null)
        => new()
        {
            Id = id ?? Ulid.NewUlid().ToString(),
            OverrideId = overrideId ?? Ulid.NewUlid().ToString(),
            Version = omitVersion == true ? null : version ?? 3,
        };

    public static IReadOnlyList<RemovePointsListOverrideRequest> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            id: Ulid.BogusString(faker),
            overrideId: Ulid.BogusString(faker),
            version: faker.Random.Int(0, 50)))];
    }
}