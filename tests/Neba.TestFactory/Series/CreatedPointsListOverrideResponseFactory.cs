using Neba.Api.Contracts.Series.CreatePointsListOverride;

namespace Neba.TestFactory.Series;

public static class CreatedPointsListOverrideResponseFactory
{
    public const string ValidOverrideId = "01JBQ5Y7K3M9N2P4R6T8V0W6E1";
    public const int ValidVersion = 4;

    public static CreatedPointsListOverrideResponse Create(string? overrideId = null, int? version = null)
        => new() { OverrideId = overrideId ?? ValidOverrideId, Version = version ?? ValidVersion };

    public static IReadOnlyList<CreatedPointsListOverrideResponse> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(Ulid.BogusString(faker), index))];
    }
}