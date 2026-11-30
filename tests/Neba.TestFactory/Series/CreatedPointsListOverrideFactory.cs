using Neba.Api.Features.Series.CreatePointsListOverride;
using Neba.Api.Features.Series.Domain;

namespace Neba.TestFactory.Series;

internal static class CreatedPointsListOverrideFactory
{
    public const string ValidOverrideId = "01JBQ5Y7K3M9N2P4R6T8V0W6E1";
    public const int ValidVersion = 4;

    public static CreatedPointsListOverride Create(PointsListOverrideId? overrideId = null, int? version = null)
        => new(overrideId ?? new PointsListOverrideId(ValidOverrideId), version ?? ValidVersion);

    public static IReadOnlyList<CreatedPointsListOverride> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return [.. Enumerable.Range(1, count).Select(index => Create(new PointsListOverrideId(Ulid.BogusString(faker)), index))];
    }
}