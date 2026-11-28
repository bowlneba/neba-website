using Neba.Api.Features.Series.GetSeriesAdvancement;

namespace Neba.TestFactory.Series;

internal static class AdvancementFinaleDtoFactory
{
    public const int ValidFinalistCount = 4;

    /// <summary>Four finalists, not Official, nothing allowed.</summary>
    public static AdvancementFinaleDto Create(
        int? finalistCount = null,
        DateTimeOffset? officialAt = null,
        bool? canReplace = null,
        bool? canEnterOrder = null,
        bool? canMarkOfficial = null)
        => new(
            finalistCount ?? ValidFinalistCount,
            officialAt,
            canReplace ?? false,
            canEnterOrder ?? false,
            canMarkOfficial ?? false);

    internal static IReadOnlyList<AdvancementFinaleDto> Bogus(int count, Faker faker)
    {
        ArgumentNullException.ThrowIfNull(faker);

        return [.. Enumerable.Range(0, count).Select(_ => Create(
            faker.Random.Int(2, 8),
            null,
            faker.Random.Bool(),
            faker.Random.Bool(),
            faker.Random.Bool()))];
    }

    public static IReadOnlyList<AdvancementFinaleDto> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);
        return Bogus(count, faker);
    }
}
